# Lootopia Global Leaderboard Backend (Reference REST Server)

Zero-dependency Node.js (`>=18`) backend for Lootopia's Global Leaderboard (`Assets/Lootopia/Scripts/Leaderboard/RestLeaderboardService.cs`).

## Security & Validation Guarantees
- **Server-side validation:** Validates `runId`, `playerId`, `nickname` (`3–16` chars), `outcome` (`Victory` | `GameOver`), and finite non-negative `finalLumenBalance`.
- **Anti-duplication:** Tracks every `runId` and rejects duplicate submissions with `HTTP 409`.
- **Personal Reset Only on Client:** `DELETE /api/v1/leaderboard/player/:playerId` deletes only that player's own entry.
- **Administrator-Only Global Reset:** `POST /api/v1/admin/leaderboard/reset` requires `Authorization: Bearer <ADMIN_RESET_TOKEN>` verified via `crypto.timingSafeEqual`. **Never store `ADMIN_RESET_TOKEN` in the Unity client.**

## Running Locally or Deploying
```bash
# PowerShell
$env:PORT = "8787"
$env:ADMIN_RESET_TOKEN = "replace-with-strong-random-secret"
node Server/LeaderboardBackend/server.mjs
```

## Connecting Unity Client
1. Deploy this server behind HTTPS (e.g., Render, Railway, Fly.io, VPS, or Supabase Edge Functions matching the same REST contract).
2. Open `Assets/Lootopia/Resources/LeaderboardConfig.asset` in Unity Inspector.
3. Set `Api Base Url` to your deployed HTTPS URL (e.g., `https://leaderboard.yourdomain.com`).
4. Leave `Api Base Url` empty for offline-only builds (Main Menu & gameplay stay 100% playable offline and queue completed runs locally).

## Executing Administrator Global Reset
```bash
curl -X POST "https://leaderboard.yourdomain.com/api/v1/admin/leaderboard/reset" \
  -H "Authorization: Bearer YOUR_ADMIN_RESET_TOKEN"
```
