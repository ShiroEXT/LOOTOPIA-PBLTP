using UnityEngine;

namespace Lootopia
{
    /// <summary>
    /// Thin scene hook kept on MainMenuCanvas so existing serialized scene references remain valid.
    /// Delegates all BGM playback, looping, volume, and fade transitions to LootopiaBgmManager
    /// to guarantee a single non-overlapping music track across Title Screen and Main Menu.
    /// </summary>
    [DisallowMultipleComponent]
    public class MainMenuMusicPlayer : MonoBehaviour
    {
        [SerializeField] private AudioClip bgmClip;
        [SerializeField, Range(0f, 0.5f)] private float bgmVolume = 0.16f;

        private void Start()
        {
            LootopiaBgmManager.EnsureInstance().PlayTrack(BgmTrack.MainMenu);
        }
    }
}
