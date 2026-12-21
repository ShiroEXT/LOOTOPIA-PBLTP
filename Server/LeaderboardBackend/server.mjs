import http from "node:http";
import fs from "node:fs";
import path from "node:path";
import crypto from "node:crypto";
import { URL } from "node:url";

const PORT = Number(process.env.PORT || 8787);
const DATA_FILE = process.env.LEADERBOARD_DATA_FILE || path.join(process.cwd(), "leaderboard_store.json");
const ADMIN_RESET_TOKEN = process.env.ADMIN_RESET_TOKEN || "";
const MAX_REASONABLE_LUMEN = 1_000_000;
const NICKNAME_REGEX = /^[A-Za-z0-9 _-]{3,16}$/;

function loadStore() {
  try {
    if (fs.existsSync(DATA_FILE)) {
      const parsed = JSON.parse(fs.readFileSync(DATA_FILE, "utf8"));
      return {
        players: parsed.players || {},
        submittedRunIds: parsed.submittedRunIds || {}
      };
    }
  } catch {
    // Fall back to fresh store
  }
  return { players: {}, submittedRunIds: {} };
}

let store = loadStore();

function saveStore() {
  fs.mkdirSync(path.dirname(DATA_FILE), { recursive: true });
  fs.writeFileSync(DATA_FILE, JSON.stringify(store, null, 2), "utf8");
}

function sendJson(res, status, obj) {
  const body = JSON.stringify(obj);
  res.writeHead(status, {
    "Content-Type": "application/json; charset=utf-8",
    "Content-Length": Buffer.byteLength(body)
  });
  res.end(body);
}

function readJsonBody(req) {
  return new Promise((resolve, reject) => {
    let raw = "";
    req.on("data", chunk => {
      raw += chunk;
      if (raw.length > 65536) {
        reject(new Error("Payload too large"));
        req.destroy();
      }
    });
    req.on("end", () => {
      try {
        resolve(raw ? JSON.parse(raw) : {});
      } catch (err) {
        reject(err);
      }
    });
    req.on("error", reject);
  });
}

function getRankedEntries() {
  const entries = Object.values(store.players);
  entries.sort((a, b) => {
    if (b.finalLumenBalance !== a.finalLumenBalance) {
      return b.finalLumenBalance - a.finalLumenBalance;
    }
    return String(a.updatedAtUtc).localeCompare(String(b.updatedAtUtc));
  });
  return entries.map((e, i) => ({
    rank: i + 1,
    playerId: e.playerId,
    nickname: e.nickname,
    finalLumenBalance: e.finalLumenBalance,
    outcome: e.outcome,
    updatedAtUtc: e.updatedAtUtc
  }));
}

function isValidAdminToken(authHeader) {
  if (!ADMIN_RESET_TOKEN || typeof authHeader !== "string") return false;
  const prefix = "Bearer ";
  if (!authHeader.startsWith(prefix)) return false;
  const provided = Buffer.from(authHeader.slice(prefix.length).trim());
  const expected = Buffer.from(ADMIN_RESET_TOKEN);
  if (provided.length !== expected.length) return false;
  return crypto.timingSafeEqual(provided, expected);
}

const server = http.createServer(async (req, res) => {
  const url = new URL(req.url || "/", `http://${req.headers.host || "localhost"}`);

  if (req.method === "GET" && url.pathname === "/api/v1/health") {
    return sendJson(res, 200, { ok: true, serverTimeUtc: new Date().toISOString() });
  }

  // GET /api/v1/leaderboard?limit=10&playerId=...
  if (req.method === "GET" && url.pathname === "/api/v1/leaderboard") {
    const limit = Math.max(1, Math.min(10, Number(url.searchParams.get("limit") || 10)));
    const playerId = (url.searchParams.get("playerId") || "").trim();
    const ranked = getRankedEntries();
    const topEntries = ranked.slice(0, limit);
    const currentPlayerEntry = playerId ? ranked.find(e => e.playerId === playerId) || null : null;
    return sendJson(res, 200, {
      topEntries,
      currentPlayerEntry,
      totalPlayers: ranked.length,
      serverTimeUtc: new Date().toISOString()
    });
  }

  // POST /api/v1/leaderboard/submit
  if (req.method === "POST" && url.pathname === "/api/v1/leaderboard/submit") {
    let body;
    try {
      body = await readJsonBody(req);
    } catch {
      return sendJson(res, 400, { accepted: false, message: "Invalid JSON payload." });
    }

    const runId = String(body.runId || "").trim();
    const playerId = String(body.playerId || "").trim();
    const nickname = String(body.nickname || "").trim().replace(/\s+/g, " ");
    const outcome = body.outcome === "Victory" ? "Victory" : (body.outcome === "GameOver" ? "GameOver" : "");
    const score = Number(body.finalLumenBalance);

    if (!runId || runId.length > 64 || !playerId || playerId.length > 64) {
      return sendJson(res, 400, { accepted: false, message: "Missing or invalid runId/playerId." });
    }
    if (!NICKNAME_REGEX.test(nickname)) {
      return sendJson(res, 400, { accepted: false, message: "Invalid nickname format." });
    }
    if (!outcome) {
      return sendJson(res, 400, { accepted: false, message: "Outcome must be Victory or GameOver." });
    }
    if (!Number.isFinite(score) || score < 0 || score > MAX_REASONABLE_LUMEN) {
      return sendJson(res, 400, { accepted: false, message: "Final Lumen Balance out of valid range." });
    }

    // Server-side anti-duplication guard
    if (store.submittedRunIds[runId]) {
      return sendJson(res, 409, { accepted: false, duplicate: true, message: "Duplicate runId rejected." });
    }

    const roundedScore = Math.round(score * 100) / 100;
    const nowIso = new Date().toISOString();
    store.submittedRunIds[runId] = nowIso;

    const existing = store.players[playerId];
    if (!existing || roundedScore >= existing.finalLumenBalance) {
      store.players[playerId] = {
        playerId,
        nickname,
        finalLumenBalance: roundedScore,
        outcome,
        updatedAtUtc: nowIso
      };
    } else {
      // Keep best score while refreshing player's latest nickname
      existing.nickname = nickname;
    }

    saveStore();
    const ranked = getRankedEntries();
    const me = ranked.find(e => e.playerId === playerId);
    return sendJson(res, 200, {
      accepted: true,
      duplicate: false,
      rank: me ? me.rank : 0,
      bestLumenBalance: me ? me.finalLumenBalance : roundedScore,
      message: "Score recorded."
    });
  }

  // DELETE /api/v1/leaderboard/player/:playerId (Personal Best Reset ONLY)
  if (req.method === "DELETE" && url.pathname.startsWith("/api/v1/leaderboard/player/")) {
    const playerId = decodeURIComponent(url.pathname.slice("/api/v1/leaderboard/player/".length)).trim();
    if (!playerId) {
      return sendJson(res, 400, { reset: false, message: "Missing playerId." });
    }
    delete store.players[playerId];
    saveStore();
    return sendJson(res, 200, { reset: true, message: "Personal best removed." });
  }

  // POST /api/v1/admin/leaderboard/reset (Authenticated Administrator ONLY)
  if (req.method === "POST" && url.pathname === "/api/v1/admin/leaderboard/reset") {
    if (!ADMIN_RESET_TOKEN) {
      return sendJson(res, 503, { reset: false, message: "Admin reset token not configured on server." });
    }
    if (!isValidAdminToken(req.headers.authorization)) {
      return sendJson(res, 401, { reset: false, message: "Unauthorized administrator token." });
    }
    store = { players: {}, submittedRunIds: {} };
    saveStore();
    return sendJson(res, 200, { reset: true, message: "Global leaderboard cleared by administrator." });
  }

  return sendJson(res, 404, { message: "Not found." });
});

server.listen(PORT, () => {
  console.log(`[Lootopia Leaderboard Server] Listening on http://127.0.0.1:${PORT}`);
});
