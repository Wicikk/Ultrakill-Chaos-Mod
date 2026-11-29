using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace UltrakillChaosMod
{
    public class ChaosHud : MonoBehaviour
    {
        private Canvas _canvas;
        private GameObject _votePanelObj;

        private TextMeshProUGUI _headerText;
        private TextMeshProUGUI _footerLeftText;
        private TextMeshProUGUI _footerTimerText;

        private readonly SlotVisual[] _slots = new SlotVisual[4];

        private RectTransform _activeListRoot;
        private TextMeshProUGUI _nextTimerText;
        private GameObject _bannerObj;
        private TextMeshProUGUI _bannerText;
        private float _bannerTimer;
        private Image _rageOverlay;
        private Image _mushroomOverlay;
        private GameObject _fakeDeathObj;
        private TextMeshProUGUI _fakeDeathSub;
        private float _fakeDeathTimer;
        private GameObject _fakeCrashObj;
        private float _fakeCrashTimer;
        private bool _fakeCrashSavedAudio;
        private float _fakeCrashSavedVol = 1f;
        private TextMeshProUGUI _warTimerText;
        private GameObject _videoObj;
        private RawImage _videoRaw;
        private VideoPlayer _videoPlayer;
        private AudioSource _videoAudio;
        private RenderTexture _videoRt;
        private bool _videoStarted;
        private bool _videoSavedAudio;
        private float _videoSavedVol = 1f;

        // Eye of Cthulhu flying screen distraction
        private RawImage _eyeImage;
        private Texture2D _eyeSheet;
        private Vector2 _eyePos = new Vector2(-200f, 150f);
        private float _eyeMoveAngle = 25f;
        private float _eyeVisualAngle = 115f;
        private float _eyeTurnTarget = 25f;
        private float _eyeRetargetTimer;
        private float _eyeAnimTimer;

        private readonly List<ActiveRowVisual> _activeRows = new List<ActiveRowVisual>();

        private TMP_FontAsset _ultrakillFont;
        private Material _ultrakillMat;

        private AudioSource _audioSource;
        private AudioClip _appearClip;
        private AudioClip _tickClip;
        private AudioClip _selectClip;

        // Challenge Selector Menu
        private GameObject _selectorObj;
        private ScrollRect _selectorScroll;
        private RectTransform _selectorContent;
        private TextMeshProUGUI _selectorTitle;
        private readonly List<SelectorItem> _selectorItems = new List<SelectorItem>();
        private List<ChallengeDef> _allDefs;
        private Action<ChallengeDef> _onPickChallenge;
        private Action _onRandomPick;
        private Action _onClearActive;
        private Action _onCloseMenu;
        private string _activeFilter = "ALL";

        private bool _built;

        private class SelectorItem
        {
            public GameObject Root;
            public ChallengeDef Def;
        }

        private class SlotVisual
        {
            public Image RowBg;
            public Image NumberBoxBg;
            public Image DimOverlay;
            public GameObject HighlightFrame;
            public TextMeshProUGUI NumberText;
            public TextMeshProUGUI NameText;
            public TextMeshProUGUI RightText;
        }

        private class ActiveRowVisual
        {
            public GameObject Root;
            public Image Accent;
            public TextMeshProUGUI NameText;
            public TextMeshProUGUI TimerText;
        }

        private static readonly Color[] BoxColors = new Color[]
        {
            new Color(0.56f, 0.09f, 0.65f, 0.98f),
            new Color(0.09f, 0.56f, 0.62f, 0.98f),
            new Color(0.64f, 0.56f, 0.08f, 0.98f),
            new Color(0.09f, 0.54f, 0.16f, 0.98f)
        };

        private static readonly Color[] RowGradLeft = new Color[]
        {
            new Color(0.45f, 0.05f, 0.52f, 0.94f),
            new Color(0.06f, 0.44f, 0.49f, 0.94f),
            new Color(0.50f, 0.43f, 0.05f, 0.94f),
            new Color(0.06f, 0.42f, 0.12f, 0.94f)
        };

        private static readonly Color[] RowGradRight = new Color[]
        {
            new Color(0.06f, 0.01f, 0.08f, 0.94f),
            new Color(0.01f, 0.06f, 0.08f, 0.94f),
            new Color(0.08f, 0.06f, 0.01f, 0.94f),
            new Color(0.01f, 0.07f, 0.02f, 0.94f)
        };

        public bool EnsureBuilt()
        {
            if (_built) return true;

            if (!TryFindUltrakillFont())
            {
                return false;
            }

            _built = true;
            BuildAudio();
            BuildCanvas();
            return true;
        }

        private bool TryFindUltrakillFont()
        {
            if (_ultrakillFont != null) return true;

            if (HudController.Instance != null && HudController.Instance.textElements != null)
            {
                for (int i = 0; i < HudController.Instance.textElements.Length; i++)
                {
                    TMP_Text t = HudController.Instance.textElements[i];
                    if (t != null && t.font != null)
                    {
                        _ultrakillFont = t.font;
                        _ultrakillMat = t.font.material;
                        return true;
                    }
                }
            }

            TMP_FontAsset[] all = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (all != null)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].name.IndexOf("VCR", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        _ultrakillFont = all[i];
                        _ultrakillMat = all[i].material;
                        return true;
                    }
                }
            }

            return false;
        }

        private void BuildAudio()
        {
            _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 0f;
            _audioSource.ignoreListenerPause = false;

            _appearClip = CreateToneClip("ChaosAppear", 0.16f, 440f, 660f, 0.22f);
            _tickClip = CreateToneClip("ChaosTick", 0.05f, 820f, 620f, 0.18f);
            _selectClip = CreateChordClip("ChaosSelect", 0.28f, new float[] { 523.25f, 659.25f, 783.99f }, 0.24f);
        }

        private static AudioClip CreateToneClip(string name, float duration, float startFreq, float endFreq, float volume)
        {
            int sampleRate = 44100;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            double phase = 0.0;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2.0 * Math.PI * freq / sampleRate;
                float env = (1f - t) * Mathf.Clamp01(t * 20f);
                data[i] = Mathf.Sin((float)phase) * env * volume;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.hideFlags = HideFlags.HideAndDontSave;
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChordClip(string name, float duration, float[] freqs, float volume)
        {
            int sampleRate = 44100;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = (1f - t) * Mathf.Clamp01(t * 25f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * (i / (float)sampleRate));
                }
                data[i] = (sum / freqs.Length) * env * volume;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.hideFlags = HideFlags.HideAndDontSave;
            clip.SetData(data, 0);
            return clip;
        }

        public void PlayAppearSound(float vol)
        {
            if (_audioSource != null && _appearClip != null && vol > 0.01f) _audioSource.PlayOneShot(_appearClip, vol);
        }

        public void PlayTickSound(float vol)
        {
            if (_audioSource != null && _tickClip != null && vol > 0.01f) _audioSource.PlayOneShot(_tickClip, vol);
        }

        public void PlaySelectSound(float vol)
        {
            if (_audioSource != null && _selectClip != null && vol > 0.01f) _audioSource.PlayOneShot(_selectClip, vol);
        }

        private void BuildCanvas()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 1200;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            GameObject rageObj = new GameObject("RageOverlay");
            rageObj.transform.SetParent(transform, false);
            RectTransform rageRt = rageObj.AddComponent<RectTransform>();
            rageRt.anchorMin = Vector2.zero;
            rageRt.anchorMax = Vector2.one;
            rageRt.offsetMin = Vector2.zero;
            rageRt.offsetMax = Vector2.zero;
            _rageOverlay = rageObj.AddComponent<Image>();
            _rageOverlay.color = new Color(0.85f, 0.04f, 0.04f, 0f);
            _rageOverlay.raycastTarget = false;
            rageObj.transform.SetAsFirstSibling();

            GameObject mushObj = new GameObject("MushroomOverlay");
            mushObj.transform.SetParent(transform, false);
            RectTransform mushRt = mushObj.AddComponent<RectTransform>();
            mushRt.anchorMin = Vector2.zero;
            mushRt.anchorMax = Vector2.one;
            mushRt.offsetMin = Vector2.zero;
            mushRt.offsetMax = Vector2.zero;
            _mushroomOverlay = mushObj.AddComponent<Image>();
            _mushroomOverlay.color = new Color(0.1f, 0.95f, 0.2f, 0f);
            _mushroomOverlay.raycastTarget = false;
            mushObj.transform.SetAsFirstSibling();

            _fakeDeathObj = new GameObject("FakeDeathOverlay");
            _fakeDeathObj.transform.SetParent(transform, false);
            RectTransform fdRt = _fakeDeathObj.AddComponent<RectTransform>();
            fdRt.anchorMin = Vector2.zero;
            fdRt.anchorMax = Vector2.one;
            fdRt.offsetMin = Vector2.zero;
            fdRt.offsetMax = Vector2.zero;
            Image fdBg = _fakeDeathObj.AddComponent<Image>();
            fdBg.color = new Color(0.32f, 0f, 0f, 0.92f);
            fdBg.raycastTarget = false;
            TextMeshProUGUI fdTitle = CreateText("FDTitle", _fakeDeathObj.transform, "YOU ARE DEAD", 72, TextAlignmentOptions.Center, new Color(1f, 0.08f, 0.08f, 1f));
            fdTitle.rectTransform.anchorMin = new Vector2(0.1f, 0.5f);
            fdTitle.rectTransform.anchorMax = new Vector2(0.9f, 0.78f);
            fdTitle.rectTransform.offsetMin = Vector2.zero;
            fdTitle.rectTransform.offsetMax = Vector2.zero;
            _fakeDeathSub = CreateText("FDSub", _fakeDeathObj.transform, "HAHAHA\n\nPRESS [R] TO RESTART", 28, TextAlignmentOptions.Center, Color.white);
            _fakeDeathSub.rectTransform.anchorMin = new Vector2(0.15f, 0.2f);
            _fakeDeathSub.rectTransform.anchorMax = new Vector2(0.85f, 0.48f);
            _fakeDeathSub.rectTransform.offsetMin = Vector2.zero;
            _fakeDeathSub.rectTransform.offsetMax = Vector2.zero;
            _fakeDeathObj.SetActive(false);

            // Realistic Windows / Unity Fake Crash Overlay
            _fakeCrashObj = new GameObject("FakeCrashOverlay");
            _fakeCrashObj.transform.SetParent(transform, false);
            RectTransform fcRt = _fakeCrashObj.AddComponent<RectTransform>();
            fcRt.anchorMin = Vector2.zero;
            fcRt.anchorMax = Vector2.one;
            fcRt.offsetMin = Vector2.zero;
            fcRt.offsetMax = Vector2.zero;
            Image fcDim = _fakeCrashObj.AddComponent<Image>();
            fcDim.color = new Color(0.85f, 0.85f, 0.85f, 0.35f);
            fcDim.raycastTarget = false;

            GameObject winBox = new GameObject("CrashDialog");
            winBox.transform.SetParent(_fakeCrashObj.transform, false);
            RectTransform wbRt = winBox.AddComponent<RectTransform>();
            wbRt.anchorMin = new Vector2(0.5f, 0.5f);
            wbRt.anchorMax = new Vector2(0.5f, 0.5f);
            wbRt.pivot = new Vector2(0.5f, 0.5f);
            wbRt.sizeDelta = new Vector2(560f, 220f);
            Image wbBg = winBox.AddComponent<Image>();
            wbBg.color = new Color(0.94f, 0.94f, 0.94f, 0.98f);
            CreateLineBorder(winBox.transform, "WinBorder", 2f, new Color(0.2f, 0.2f, 0.2f, 1f));

            GameObject titleBar = new GameObject("TitleBar");
            titleBar.transform.SetParent(winBox.transform, false);
            RectTransform tbRt = titleBar.AddComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 1f);
            tbRt.anchorMax = new Vector2(1f, 1f);
            tbRt.pivot = new Vector2(0.5f, 1f);
            tbRt.anchoredPosition = Vector2.zero;
            tbRt.sizeDelta = new Vector2(0f, 36f);
            Image tbImg = titleBar.AddComponent<Image>();
            tbImg.color = new Color(0.12f, 0.12f, 0.15f, 1f);

            TextMeshProUGUI tbTxt = CreateText("CrashTitle", titleBar.transform, "ULTRAKILL - Unity 2022.3.20f1_c921a3", 15, TextAlignmentOptions.Left, Color.white);
            tbTxt.rectTransform.anchorMin = Vector2.zero;
            tbTxt.rectTransform.anchorMax = Vector2.one;
            tbTxt.rectTransform.offsetMin = new Vector2(12f, 2f);
            tbTxt.rectTransform.offsetMax = new Vector2(-12f, -2f);

            TextMeshProUGUI bodyTxt = CreateText("CrashBody", winBox.transform,
                "ULTRAKILL.exe caused an Access Violation (0xc0000005)\nin module UnityPlayer.dll at 0033:7ff9a412e8b0.\n\nCollecting crash dump...\nPlease wait while Windows reports the problem.",
                16, TextAlignmentOptions.Left, new Color(0.1f, 0.1f, 0.1f, 1f));
            bodyTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            bodyTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            bodyTxt.rectTransform.offsetMin = new Vector2(22f, 20f);
            bodyTxt.rectTransform.offsetMax = new Vector2(-22f, -48f);
            _fakeCrashObj.SetActive(false);

            _warTimerText = CreateText("WarTimerText", transform, "", 32, TextAlignmentOptions.Center, new Color(1f, 0.22f, 0.14f, 1f));
            RectTransform wtRt = _warTimerText.rectTransform;
            wtRt.anchorMin = new Vector2(0.2f, 0.85f);
            wtRt.anchorMax = new Vector2(0.8f, 0.94f);
            wtRt.offsetMin = Vector2.zero;
            wtRt.offsetMax = Vector2.zero;
            _warTimerText.gameObject.SetActive(false);

            _videoObj = new GameObject("FullscreenVideoOverlay");
            _videoObj.transform.SetParent(transform, false);
            RectTransform vRt = _videoObj.AddComponent<RectTransform>();
            vRt.anchorMin = Vector2.zero;
            vRt.anchorMax = Vector2.one;
            vRt.offsetMin = Vector2.zero;
            vRt.offsetMax = Vector2.zero;
            _videoRaw = _videoObj.AddComponent<RawImage>();
            _videoRaw.color = Color.white;
            _videoRaw.raycastTarget = false;
            _videoAudio = _videoObj.AddComponent<AudioSource>();
            _videoAudio.spatialBlend = 0f;
            _videoAudio.volume = 1f;
            _videoAudio.ignoreListenerVolume = true;
            _videoAudio.ignoreListenerPause = true;
            _videoPlayer = _videoObj.AddComponent<VideoPlayer>();
            _videoPlayer.playOnAwake = false;
            _videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            _videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            _videoPlayer.SetTargetAudioSource(0, _videoAudio);
            _videoPlayer.loopPointReached += delegate { StopFullscreenVideo(); };
            _videoObj.SetActive(false);

            GameObject eyeObj = new GameObject("EyeOfCthulhuOverlay");
            eyeObj.transform.SetParent(transform, false);
            RectTransform eyeRt = eyeObj.AddComponent<RectTransform>();
            eyeRt.anchorMin = new Vector2(0.5f, 0.5f);
            eyeRt.anchorMax = new Vector2(0.5f, 0.5f);
            eyeRt.pivot = new Vector2(0.5f, 0.5f);
            eyeRt.sizeDelta = new Vector2(150f, 220f);
            _eyeImage = eyeObj.AddComponent<RawImage>();
            _eyeImage.raycastTarget = false;
            LoadEyeSheet();
            if (_eyeSheet != null)
            {
                _eyeImage.texture = _eyeSheet;
                _eyeImage.uvRect = new Rect(0f, 0f, 1f / 3f, 1f);
            }
            eyeObj.SetActive(false);

            // 1. Next Event small timer in top-right corner
            _nextTimerText = CreateText("NextTimer", transform, "", 17, TextAlignmentOptions.Right, new Color(1f, 1f, 1f, 0.88f));
            RectTransform ntRect = _nextTimerText.rectTransform;
            ntRect.anchorMin = new Vector2(1f, 1f);
            ntRect.anchorMax = new Vector2(1f, 1f);
            ntRect.pivot = new Vector2(1f, 1f);
            ntRect.anchoredPosition = new Vector2(-28f, -12f);
            ntRect.sizeDelta = new Vector2(360f, 24f);

            // 2. Main DOORS Random Event Window
            _votePanelObj = new GameObject("DoorsVotePanel");
            _votePanelObj.transform.SetParent(transform, false);
            RectTransform voteRect = _votePanelObj.AddComponent<RectTransform>();
            voteRect.anchorMin = new Vector2(1f, 1f);
            voteRect.anchorMax = new Vector2(1f, 1f);
            voteRect.pivot = new Vector2(1f, 1f);
            voteRect.anchoredPosition = new Vector2(-28f, -40f);
            voteRect.sizeDelta = new Vector2(490f, 260f);

            // Header: RANDOM EVENT
            _headerText = CreateText("Header", _votePanelObj.transform, "RANDOM EVENT", 30, TextAlignmentOptions.Right, Color.white);
            RectTransform headerRect = _headerText.rectTransform;
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(1f, 1f);
            headerRect.anchoredPosition = new Vector2(0f, 0f);
            headerRect.sizeDelta = new Vector2(0f, 36f);

            // Outer box (490x186)
            GameObject boxObj = new GameObject("TableBox");
            boxObj.transform.SetParent(_votePanelObj.transform, false);
            RectTransform boxRect = boxObj.AddComponent<RectTransform>();
            boxRect.anchorMin = new Vector2(0f, 1f);
            boxRect.anchorMax = new Vector2(1f, 1f);
            boxRect.pivot = new Vector2(0.5f, 1f);
            boxRect.anchoredPosition = new Vector2(0f, -38f);
            boxRect.sizeDelta = new Vector2(0f, 186f);

            Image boxBg = boxObj.AddComponent<Image>();
            boxBg.color = new Color(0.02f, 0.02f, 0.03f, 0.94f);
            boxBg.raycastTarget = false;

            float rowHeight = 44f;
            float gap = 2f;

            GameObject rowsContainer = new GameObject("RowsContainer");
            rowsContainer.transform.SetParent(boxObj.transform, false);
            RectTransform rcRect = rowsContainer.AddComponent<RectTransform>();
            rcRect.anchorMin = Vector2.zero;
            rcRect.anchorMax = Vector2.one;
            rcRect.offsetMin = new Vector2(2f, 2f);
            rcRect.offsetMax = new Vector2(-2f, -2f);

            for (int i = 0; i < 4; i++)
            {
                float yTop = -(i * (rowHeight + gap));
                _slots[i] = CreateSlotRow(rowsContainer.transform, i, yTop, rowHeight);

                if (i < 3)
                {
                    GameObject sepObj = new GameObject("Sep_" + i);
                    sepObj.transform.SetParent(rowsContainer.transform, false);
                    RectTransform sepRect = sepObj.AddComponent<RectTransform>();
                    sepRect.anchorMin = new Vector2(0f, 1f);
                    sepRect.anchorMax = new Vector2(1f, 1f);
                    sepRect.pivot = new Vector2(0.5f, 1f);
                    sepRect.anchoredPosition = new Vector2(0f, yTop - rowHeight);
                    sepRect.sizeDelta = new Vector2(0f, gap);
                    Image sepImg = sepObj.AddComponent<Image>();
                    sepImg.color = new Color(1f, 1f, 1f, 0.80f);
                    sepImg.raycastTarget = false;
                }
            }

            CreateLineBorder(boxObj.transform, "OuterBorder", 2f, new Color(1f, 1f, 1f, 0.95f));

            // Footer Left & Right Timer (no skip hints!)
            _footerLeftText = CreateText("FooterLeft", _votePanelObj.transform, "ROLLING RANDOM EVENT...", 19, TextAlignmentOptions.Left, Color.white);
            RectTransform flRect = _footerLeftText.rectTransform;
            flRect.anchorMin = new Vector2(0f, 1f);
            flRect.anchorMax = new Vector2(1f, 1f);
            flRect.pivot = new Vector2(0f, 1f);
            flRect.anchoredPosition = new Vector2(2f, -228f);
            flRect.sizeDelta = new Vector2(-96f, 28f);

            _footerTimerText = CreateText("FooterTimer", _votePanelObj.transform, "8s", 22, TextAlignmentOptions.Right, Color.white);
            RectTransform ftRect = _footerTimerText.rectTransform;
            ftRect.anchorMin = new Vector2(1f, 1f);
            ftRect.anchorMax = new Vector2(1f, 1f);
            ftRect.pivot = new Vector2(1f, 1f);
            ftRect.anchoredPosition = new Vector2(-2f, -228f);
            ftRect.sizeDelta = new Vector2(90f, 28f);

            _votePanelObj.SetActive(false);

            // 3. Active Challenges list
            GameObject activeObj = new GameObject("ActiveChallengesRoot");
            activeObj.transform.SetParent(transform, false);
            _activeListRoot = activeObj.AddComponent<RectTransform>();
            _activeListRoot.anchorMin = new Vector2(1f, 1f);
            _activeListRoot.anchorMax = new Vector2(1f, 1f);
            _activeListRoot.pivot = new Vector2(1f, 1f);
            _activeListRoot.anchoredPosition = new Vector2(-28f, -42f);
            _activeListRoot.sizeDelta = new Vector2(360f, 520f);

            // 4. Center-top announcement banner
            _bannerObj = new GameObject("Banner");
            _bannerObj.transform.SetParent(transform, false);
            _bannerText = CreateText("BannerText", _bannerObj.transform, "", 25, TextAlignmentOptions.Center, new Color(1f, 0.92f, 0.35f, 1f));
            RectTransform bRect = _bannerText.rectTransform;
            bRect.anchorMin = new Vector2(0.5f, 1f);
            bRect.anchorMax = new Vector2(0.5f, 1f);
            bRect.pivot = new Vector2(0.5f, 1f);
            bRect.anchoredPosition = new Vector2(0f, -64f);
            bRect.sizeDelta = new Vector2(900f, 44f);
            _bannerObj.SetActive(false);

            // 5. Challenge Selector Menu (center screen, toggled with F7)
            BuildSelectorMenu();
        }

        public void ConfigureSelector(List<ChallengeDef> allDefs, Action<ChallengeDef> onPick, Action onRandom, Action onClear, Action onClose)
        {
            _allDefs = allDefs;
            _onPickChallenge = onPick;
            _onRandomPick = onRandom;
            _onClearActive = onClear;
            _onCloseMenu = onClose;
            if (_built)
            {
                RebuildSelectorList();
            }
        }

        public void SetSelectorOpen(bool open)
        {
            if (!EnsureBuilt()) return;
            if (_selectorObj != null && _selectorObj.activeSelf != open)
            {
                _selectorObj.SetActive(open);
                if (open)
                {
                    if (_selectorItems.Count == 0 && _allDefs != null) RebuildSelectorList();
                    if (_selectorScroll != null) _selectorScroll.verticalNormalizedPosition = 1f;
                }
            }
        }

        private void BuildSelectorMenu()
        {
            _selectorObj = new GameObject("ChallengeSelectorMenu");
            _selectorObj.transform.SetParent(transform, false);
            RectTransform rootRect = _selectorObj.AddComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.anchoredPosition = Vector2.zero;
            rootRect.sizeDelta = new Vector2(780f, 620f);

            Image bg = _selectorObj.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.03f, 0.05f, 0.96f);
            bg.raycastTarget = true;

            CreateLineBorder(_selectorObj.transform, "MenuBorder", 2f, new Color(1f, 1f, 1f, 0.95f));

            // Title
            _selectorTitle = CreateText("MenuTitle", _selectorObj.transform, "ALL CHALLENGES (CLICK TO ACTIVATE)", 22, TextAlignmentOptions.Left, Color.white);
            RectTransform tRt = _selectorTitle.rectTransform;
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.pivot = new Vector2(0f, 1f);
            tRt.anchoredPosition = new Vector2(16f, -12f);
            tRt.sizeDelta = new Vector2(-360f, 34f);

            // Top Action Buttons: RANDOM, CLEAR, CLOSE
            CreateMenuButton(_selectorObj.transform, "BtnRandom", "RANDOM", new Vector2(-232f, -12f), new Vector2(100f, 32f), new Color(0.12f, 0.52f, 0.22f, 1f), delegate
            {
                if (_onRandomPick != null) _onRandomPick();
            });
            CreateMenuButton(_selectorObj.transform, "BtnClear", "CLEAR ALL", new Vector2(-124f, -12f), new Vector2(106f, 32f), new Color(0.62f, 0.36f, 0.08f, 1f), delegate
            {
                if (_onClearActive != null) _onClearActive();
            });
            CreateMenuButton(_selectorObj.transform, "BtnClose", "CLOSE", new Vector2(-16f, -12f), new Vector2(96f, 32f), new Color(0.62f, 0.12f, 0.16f, 1f), delegate
            {
                if (_onCloseMenu != null) _onCloseMenu();
            });

            // Filter tabs
            string[] filters = new string[] { "ALL", "SPAWN", "HARD", "FUN/CHAOS", "BUFF" };
            float fx = 16f;
            for (int i = 0; i < filters.Length; i++)
            {
                string fName = filters[i];
                float w = fName == "FUN/CHAOS" ? 124f : 94f;
                CreateFilterButton(_selectorObj.transform, "Filter_" + fName, fName, new Vector2(fx, -54f), new Vector2(w, 28f), delegate
                {
                    _activeFilter = fName;
                    ApplySelectorFilter();
                });
                fx += w + 8f;
            }

            // ScrollRect + Viewport
            GameObject scrollObj = new GameObject("ScrollView");
            scrollObj.transform.SetParent(_selectorObj.transform, false);
            RectTransform sRt = scrollObj.AddComponent<RectTransform>();
            sRt.anchorMin = Vector2.zero;
            sRt.anchorMax = Vector2.one;
            sRt.offsetMin = new Vector2(16f, 16f);
            sRt.offsetMax = new Vector2(-16f, -92f);

            _selectorScroll = scrollObj.AddComponent<ScrollRect>();
            _selectorScroll.horizontal = false;
            _selectorScroll.vertical = true;
            _selectorScroll.scrollSensitivity = 40f;
            _selectorScroll.movementType = ScrollRect.MovementType.Clamped;

            GameObject vpObj = new GameObject("Viewport");
            vpObj.transform.SetParent(scrollObj.transform, false);
            RectTransform vpRt = vpObj.AddComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = Vector2.zero;
            Image vpImg = vpObj.AddComponent<Image>();
            vpImg.color = new Color(0.01f, 0.01f, 0.02f, 0.65f);
            vpImg.raycastTarget = true;
            vpObj.AddComponent<RectMask2D>();
            _selectorScroll.viewport = vpRt;

            GameObject contentObj = new GameObject("Content");
            contentObj.transform.SetParent(vpObj.transform, false);
            _selectorContent = contentObj.AddComponent<RectTransform>();
            _selectorContent.anchorMin = new Vector2(0f, 1f);
            _selectorContent.anchorMax = new Vector2(1f, 1f);
            _selectorContent.pivot = new Vector2(0.5f, 1f);
            _selectorContent.anchoredPosition = Vector2.zero;
            _selectorContent.sizeDelta = new Vector2(0f, 400f);

            GridLayoutGroup grid = contentObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(360f, 38f);
            grid.spacing = new Vector2(10f, 8f);
            grid.padding = new RectOffset(8, 8, 8, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            ContentSizeFitter csf = contentObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _selectorScroll.content = _selectorContent;

            if (_allDefs != null) RebuildSelectorList();
            _selectorObj.SetActive(false);
        }

        private void CreateMenuButton(Transform parent, string name, string label, Vector2 topRightPos, Vector2 size, Color bgColor, Action onClick)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = topRightPos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            img.raycastTarget = true;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(delegate { if (onClick != null) onClick(); });

            TextMeshProUGUI txt = CreateText("Txt", go.transform, label, 15, TextAlignmentOptions.Center, Color.white);
            RectTransform trt = txt.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
        }

        private void CreateFilterButton(Transform parent, string name, string label, Vector2 topLeftPos, Vector2 size, Action onClick)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeftPos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.color = new Color(0.16f, 0.16f, 0.22f, 1f);
            img.raycastTarget = true;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(delegate { if (onClick != null) onClick(); });

            TextMeshProUGUI txt = CreateText("Txt", go.transform, label, 14, TextAlignmentOptions.Center, Color.white);
            RectTransform trt = txt.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
        }

        private void RebuildSelectorList()
        {
            if (_selectorContent == null || _allDefs == null) return;

            for (int i = 0; i < _selectorItems.Count; i++)
            {
                if (_selectorItems[i].Root != null) UnityEngine.Object.Destroy(_selectorItems[i].Root);
            }
            _selectorItems.Clear();

            if (_selectorTitle != null)
            {
                _selectorTitle.text = string.Format("ALL CHALLENGES ({0}) - CLICK TO ACTIVATE", _allDefs.Count);
            }

            for (int i = 0; i < _allDefs.Count; i++)
            {
                ChallengeDef def = _allDefs[i];
                GameObject btnObj = new GameObject("Item_" + def.Id);
                btnObj.transform.SetParent(_selectorContent, false);

                Image bg = btnObj.AddComponent<Image>();
                bg.color = new Color(0.09f, 0.09f, 0.13f, 0.96f);
                bg.raycastTarget = true;

                Button btn = btnObj.AddComponent<Button>();
                btn.targetGraphic = bg;
                ChallengeDef captured = def;
                btn.onClick.AddListener(delegate
                {
                    if (_onPickChallenge != null) _onPickChallenge(captured);
                });

                CreateLineBorder(btnObj.transform, "ItemBorder", 1f, new Color(1f, 1f, 1f, 0.25f));

                GameObject acc = new GameObject("Accent");
                acc.transform.SetParent(btnObj.transform, false);
                RectTransform accRt = acc.AddComponent<RectTransform>();
                accRt.anchorMin = new Vector2(0f, 0f);
                accRt.anchorMax = new Vector2(0f, 1f);
                accRt.pivot = new Vector2(0f, 0.5f);
                accRt.anchoredPosition = Vector2.zero;
                accRt.sizeDelta = new Vector2(6f, 0f);
                Image accImg = acc.AddComponent<Image>();
                accImg.color = GetTierColor(def.Tier);
                accImg.raycastTarget = false;

                TextMeshProUGUI nameTxt = CreateText("Name", btnObj.transform, def.DisplayName, 14, TextAlignmentOptions.Left, Color.white);
                RectTransform nRt = nameTxt.rectTransform;
                nRt.anchorMin = Vector2.zero;
                nRt.anchorMax = Vector2.one;
                nRt.offsetMin = new Vector2(12f, 2f);
                nRt.offsetMax = new Vector2(-62f, -2f);
                nameTxt.enableWordWrapping = false;
                nameTxt.overflowMode = TextOverflowModes.Ellipsis;
                nameTxt.enableAutoSizing = true;
                nameTxt.fontSizeMin = 10f;
                nameTxt.fontSizeMax = 14f;

                TextMeshProUGUI tagTxt = CreateText("Tag", btnObj.transform, def.GetRightLabel(), 13, TextAlignmentOptions.Right, new Color(1f, 0.92f, 0.35f, 1f));
                RectTransform tagRt = tagTxt.rectTransform;
                tagRt.anchorMin = new Vector2(1f, 0f);
                tagRt.anchorMax = new Vector2(1f, 1f);
                tagRt.pivot = new Vector2(1f, 0.5f);
                tagRt.anchoredPosition = new Vector2(-8f, 0f);
                tagRt.sizeDelta = new Vector2(54f, 0f);

                _selectorItems.Add(new SelectorItem { Root = btnObj, Def = def });
            }

            ApplySelectorFilter();
        }

        private void ApplySelectorFilter()
        {
            for (int i = 0; i < _selectorItems.Count; i++)
            {
                SelectorItem item = _selectorItems[i];
                if (item.Root == null || item.Def == null) continue;

                bool show = true;
                if (_activeFilter == "SPAWN")
                {
                    show = item.Def.Id.StartsWith("spawn_") || item.Def.Id == "landmines_everywhere" || item.Def.Id == "parry_ring";
                }
                else if (_activeFilter == "HARD")
                {
                    show = item.Def.Tier == ChallengeTier.Hard || item.Def.Tier == ChallengeTier.Extreme;
                }
                else if (_activeFilter == "FUN/CHAOS")
                {
                    show = item.Def.Tier == ChallengeTier.Fun || item.Def.Tier == ChallengeTier.Chaos || item.Def.Tier == ChallengeTier.Easy || item.Def.Tier == ChallengeTier.Medium;
                }
                else if (_activeFilter == "BUFF")
                {
                    show = item.Def.Tier == ChallengeTier.Buff;
                }

                item.Root.SetActive(show);
            }

            if (_selectorScroll != null) _selectorScroll.verticalNormalizedPosition = 1f;
        }

        private SlotVisual CreateSlotRow(Transform parent, int index, float yTop, float height)
        {
            SlotVisual sv = new SlotVisual();

            GameObject rowObj = new GameObject("Slot_" + (index + 1));
            rowObj.transform.SetParent(parent, false);
            RectTransform rowRect = rowObj.AddComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);
            rowRect.anchoredPosition = new Vector2(0f, yTop);
            rowRect.sizeDelta = new Vector2(0f, height);

            sv.RowBg = rowObj.AddComponent<Image>();
            sv.RowBg.sprite = CreateHorizontalGradientSprite(RowGradLeft[index], RowGradRight[index]);
            sv.RowBg.type = Image.Type.Simple;
            sv.RowBg.color = Color.white;
            sv.RowBg.raycastTarget = false;

            GameObject numBox = new GameObject("NumberBox");
            numBox.transform.SetParent(rowObj.transform, false);
            RectTransform numRect = numBox.AddComponent<RectTransform>();
            numRect.anchorMin = new Vector2(0f, 0f);
            numRect.anchorMax = new Vector2(0f, 1f);
            numRect.pivot = new Vector2(0f, 0.5f);
            numRect.anchoredPosition = Vector2.zero;
            numRect.sizeDelta = new Vector2(46f, 0f);

            sv.NumberBoxBg = numBox.AddComponent<Image>();
            sv.NumberBoxBg.color = BoxColors[index];
            sv.NumberBoxBg.raycastTarget = false;

            GameObject divObj = new GameObject("Divider");
            divObj.transform.SetParent(numBox.transform, false);
            RectTransform divRect = divObj.AddComponent<RectTransform>();
            divRect.anchorMin = new Vector2(1f, 0f);
            divRect.anchorMax = new Vector2(1f, 1f);
            divRect.pivot = new Vector2(1f, 0.5f);
            divRect.anchoredPosition = Vector2.zero;
            divRect.sizeDelta = new Vector2(1.5f, 0f);
            Image divImg = divObj.AddComponent<Image>();
            divImg.color = new Color(1f, 1f, 1f, 0.65f);
            divImg.raycastTarget = false;

            sv.NumberText = CreateText("NumText", numBox.transform, (index + 1).ToString(), 24, TextAlignmentOptions.Center, Color.white);
            RectTransform ntRect = sv.NumberText.rectTransform;
            ntRect.anchorMin = Vector2.zero;
            ntRect.anchorMax = Vector2.one;
            ntRect.offsetMin = Vector2.zero;
            ntRect.offsetMax = Vector2.zero;

            sv.NameText = CreateText("NameText", rowObj.transform, "", 19, TextAlignmentOptions.Left, Color.white);
            RectTransform nameRect = sv.NameText.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 0f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.offsetMin = new Vector2(56f, 2f);
            nameRect.offsetMax = new Vector2(-84f, -2f);
            sv.NameText.enableWordWrapping = false;
            sv.NameText.overflowMode = TextOverflowModes.Ellipsis;
            sv.NameText.enableAutoSizing = true;
            sv.NameText.fontSizeMin = 12f;
            sv.NameText.fontSizeMax = 19f;

            sv.RightText = CreateText("RightText", rowObj.transform, "", 17, TextAlignmentOptions.Right, new Color(1f, 1f, 1f, 0.95f));
            RectTransform rRect = sv.RightText.rectTransform;
            rRect.anchorMin = new Vector2(1f, 0f);
            rRect.anchorMax = new Vector2(1f, 1f);
            rRect.pivot = new Vector2(1f, 0.5f);
            rRect.anchoredPosition = new Vector2(-10f, 0f);
            rRect.sizeDelta = new Vector2(74f, 0f);

            GameObject dimObj = new GameObject("DimOverlay");
            dimObj.transform.SetParent(rowObj.transform, false);
            RectTransform dimRect = dimObj.AddComponent<RectTransform>();
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;
            sv.DimOverlay = dimObj.AddComponent<Image>();
            sv.DimOverlay.color = new Color(0f, 0f, 0f, 0f);
            sv.DimOverlay.raycastTarget = false;

            sv.HighlightFrame = CreateLineBorder(rowObj.transform, "HighlightFrame", 3f, new Color(1f, 1f, 1f, 1f));
            sv.HighlightFrame.SetActive(false);

            return sv;
        }

        private static GameObject CreateLineBorder(Transform parent, string name, float thickness, Color color)
        {
            GameObject holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            RectTransform hRect = holder.AddComponent<RectTransform>();
            hRect.anchorMin = Vector2.zero;
            hRect.anchorMax = Vector2.one;
            hRect.offsetMin = Vector2.zero;
            hRect.offsetMax = Vector2.zero;

            CreateEdge(holder.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, thickness), color);
            CreateEdge(holder.transform, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, thickness), color);
            CreateEdge(holder.transform, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(thickness, 0f), color);
            CreateEdge(holder.transform, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(thickness, 0f), color);

            return holder;
        }

        private static void CreateEdge(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 sizeDelta, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = sizeDelta;
            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize, TextAlignmentOptions align, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = _ultrakillFont;
            if (_ultrakillMat != null) tmp.fontSharedMaterial = _ultrakillMat;

            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;

            return tmp;
        }

        private static Sprite CreateHorizontalGradientSprite(Color left, Color right)
        {
            int w = 64;
            Texture2D tex = new Texture2D(w, 1, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            for (int x = 0; x < w; x++)
            {
                float t = (float)x / (w - 1);
                tex.SetPixel(x, 0, Color.Lerp(left, right, t));
            }
            tex.Apply();

            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, 1), new Vector2(0.5f, 0.5f));
            sp.hideFlags = HideFlags.HideAndDontSave;
            return sp;
        }

        public void PlayFullscreenVideo(string filePath)
        {
            if (!EnsureBuilt() || _videoObj == null || _videoPlayer == null) return;
            if (_videoRt == null)
            {
                _videoRt = new RenderTexture(1280, 720, 0);
                _videoRaw.texture = _videoRt;
                _videoPlayer.targetTexture = _videoRt;
            }
            if (!_videoSavedAudio)
            {
                _videoSavedVol = AudioListener.volume;
                _videoSavedAudio = true;
            }
            AudioListener.volume = 0f;
            Time.timeScale = 0f;

            _videoPlayer.url = filePath;
            _videoObj.SetActive(true);
            _videoObj.transform.SetAsLastSibling();
            _videoStarted = true;
            _videoPlayer.Play();
        }

        public void StopFullscreenVideo()
        {
            bool wasPlaying = _videoStarted;
            _videoStarted = false;
            if (_videoPlayer != null) _videoPlayer.Stop();
            if (_videoObj != null) _videoObj.SetActive(false);
            if (wasPlaying)
            {
                Time.timeScale = 1f;
                if (_videoSavedAudio)
                {
                    AudioListener.volume = _videoSavedVol;
                    _videoSavedAudio = false;
                }
            }
        }

        public void SetWarTimer(bool visible, float secondsLeft, int aliveCount)
        {
            if (!EnsureBuilt() || _warTimerText == null) return;
            if (!visible)
            {
                if (_warTimerText.gameObject.activeSelf) _warTimerText.gameObject.SetActive(false);
                return;
            }
            if (!_warTimerText.gameObject.activeSelf) _warTimerText.gameObject.SetActive(true);
            float clamped = Mathf.Max(0f, secondsLeft);
            int secs = Mathf.FloorToInt(clamped);
            int ms = Mathf.FloorToInt((clamped - secs) * 100f);
            _warTimerText.text = string.Format("00:{0:00}.<size=22>{1:00}</size>\n<size=18>KILL ALL ({2} LEFT)</size>", secs, ms, aliveCount);
        }

        public void ShowFakeCrashOverlay(float duration)
        {
            if (!EnsureBuilt() || _fakeCrashObj == null) return;
            if (!_fakeCrashSavedAudio)
            {
                _fakeCrashSavedVol = AudioListener.volume;
                _fakeCrashSavedAudio = true;
            }
            AudioListener.volume = 0f;
            Time.timeScale = 0f;
            _fakeCrashTimer = duration;
            _fakeCrashObj.SetActive(true);
            _fakeCrashObj.transform.SetAsLastSibling();
            try { System.Media.SystemSounds.Hand.Play(); } catch { }
        }

        private void HideFakeCrashOverlay()
        {
            _fakeCrashTimer = 0f;
            if (_fakeCrashObj != null && _fakeCrashObj.activeSelf)
            {
                _fakeCrashObj.SetActive(false);
                Time.timeScale = 1f;
                if (_fakeCrashSavedAudio)
                {
                    AudioListener.volume = _fakeCrashSavedVol;
                    _fakeCrashSavedAudio = false;
                }
            }
        }

        public void ShowFakeDeathOverlay(float duration)
        {
            if (!EnsureBuilt() || _fakeDeathObj == null) return;
            _fakeDeathTimer = duration;
            _fakeDeathObj.SetActive(true);
            _fakeDeathObj.transform.SetAsLastSibling();
        }

        public void ShowBanner(string message, float duration = 2.6f)
        {
            if (!EnsureBuilt()) return;
            if (_bannerText != null && _bannerObj != null)
            {
                _bannerText.text = message;
                _bannerTimer = duration;
                _bannerObj.SetActive(true);
            }
        }

        public void SetVoteVisible(bool visible, ChallengeDef[] candidates, float timeRemaining, int highlightedIndex, bool isFinalResult, string openKeyLabel)
        {
            if (!EnsureBuilt()) return;
            if (_votePanelObj == null) return;

            if (_votePanelObj.activeSelf != visible)
            {
                _votePanelObj.SetActive(visible);
            }
            if (!visible) return;

            if (candidates != null && candidates.Length == 4)
            {
                for (int i = 0; i < 4; i++)
                {
                    ChallengeDef def = candidates[i];
                    SlotVisual sv = _slots[i];
                    if (def != null)
                    {
                        sv.NameText.text = def.DisplayName;
                        sv.RightText.text = def.GetRightLabel();
                    }

                    bool isHighlighted = (i == highlightedIndex);
                    sv.HighlightFrame.SetActive(isHighlighted);

                    if (isFinalResult)
                    {
                        sv.DimOverlay.color = isHighlighted ? new Color(1f, 1f, 1f, 0.08f) : new Color(0f, 0f, 0f, 0.62f);
                    }
                    else
                    {
                        sv.DimOverlay.color = isHighlighted ? new Color(1f, 1f, 1f, 0.14f) : new Color(0f, 0f, 0f, 0f);
                    }
                }
            }

            if (isFinalResult && highlightedIndex >= 0 && highlightedIndex < 4 && candidates != null && candidates[highlightedIndex] != null)
            {
                _footerLeftText.text = "SELECTED: " + candidates[highlightedIndex].DisplayName;
                _footerLeftText.color = new Color(1f, 0.92f, 0.35f, 1f);
                _footerTimerText.text = "ACTIVE!";
                _footerTimerText.color = new Color(1f, 0.92f, 0.35f, 1f);
            }
            else
            {
                _footerLeftText.text = "ROLLING RANDOM EVENT...";
                _footerLeftText.color = Color.white;
                _footerTimerText.text = string.Format("{0}s", Mathf.Max(0, Mathf.CeilToInt(timeRemaining)));
                _footerTimerText.color = Color.white;
            }
        }

        private void LoadEyeSheet()
        {
            if (_eyeSheet != null) return;
            try
            {
                using (System.IO.Stream s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("eye_cthulhu_sheet.png"))
                {
                    if (s == null) return;
                    byte[] bytes = new byte[s.Length];
                    int read = 0;
                    while (read < bytes.Length)
                    {
                        int n = s.Read(bytes, read, bytes.Length - read);
                        if (n <= 0) break;
                        read += n;
                    }
                    Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (ImageConversion.LoadImage(tex, bytes))
                    {
                        tex.filterMode = FilterMode.Point;
                        tex.wrapMode = TextureWrapMode.Clamp;
                        _eyeSheet = tex;
                    }
                }
            }
            catch { }
        }

        public void UpdateActiveHud(List<ActiveChallenge> activeList, float nextEventSeconds, bool showNextTimer, bool showActiveList, bool votePanelOpen, bool inLevel, string hintLabel, bool v1Raged = false, bool mushrooms = false, bool eyeOfCthulhu = false)
        {
            if (!EnsureBuilt()) return;

            if (_rageOverlay != null)
            {
                if (inLevel && v1Raged)
                {
                    float a = 0.14f + Mathf.Sin(Time.unscaledTime * 6f) * 0.04f;
                    _rageOverlay.color = new Color(0.88f, 0.03f, 0.03f, a);
                }
                else
                {
                    _rageOverlay.color = new Color(0.88f, 0.03f, 0.03f, 0f);
                }
            }

            if (_mushroomOverlay != null)
            {
                if (inLevel && mushrooms)
                {
                    float t = Time.unscaledTime;
                    float g = 0.85f + Mathf.Sin(t * 2.5f) * 0.15f;
                    float r = 0.08f + Mathf.Sin(t * 1.7f) * 0.06f;
                    float b = 0.18f + Mathf.Cos(t * 3.1f) * 0.14f;
                    float a = 0.34f + Mathf.Sin(t * 4.0f) * 0.06f;
                    _mushroomOverlay.color = new Color(r, g, b, a);
                }
                else
                {
                    _mushroomOverlay.color = new Color(0.1f, 0.95f, 0.2f, 0f);
                }
            }

            if (!inLevel)
            {
                if (_nextTimerText != null) _nextTimerText.text = "";
                if (_activeListRoot != null) _activeListRoot.gameObject.SetActive(false);
                if (_votePanelObj != null) _votePanelObj.SetActive(false);
                if (_bannerObj != null) _bannerObj.SetActive(false);
                if (_selectorObj != null) _selectorObj.SetActive(false);
                if (_fakeDeathObj != null) _fakeDeathObj.SetActive(false);
                HideFakeCrashOverlay();
                if (_warTimerText != null) _warTimerText.gameObject.SetActive(false);
                if (_eyeImage != null) _eyeImage.gameObject.SetActive(false);
                StopFullscreenVideo();
                return;
            }

            if (_fakeCrashObj != null && _fakeCrashTimer > 0f)
            {
                _fakeCrashTimer -= Time.unscaledDeltaTime;
                if (_fakeCrashTimer <= 0f) HideFakeCrashOverlay();
            }

            if (_eyeImage != null)
            {
                if (eyeOfCthulhu)
                {
                    if (!_eyeImage.gameObject.activeSelf) _eyeImage.gameObject.SetActive(true);
                    float udt = Time.unscaledDeltaTime;

                    // Smoothly steer away from screen edges instead of snapping
                    _eyeRetargetTimer -= udt;
                    bool nearEdge = Mathf.Abs(_eyePos.x) > 620f || Mathf.Abs(_eyePos.y) > 290f;
                    if (nearEdge)
                    {
                        Vector2 toCenter = (-_eyePos).normalized;
                        _eyeTurnTarget = Mathf.Atan2(toCenter.y, toCenter.x) * Mathf.Rad2Deg + UnityEngine.Random.Range(-35f, 35f);
                        _eyeRetargetTimer = 1.2f;
                    }
                    else if (_eyeRetargetTimer <= 0f)
                    {
                        _eyeRetargetTimer = UnityEngine.Random.Range(1.5f, 3.0f);
                        _eyeTurnTarget = _eyeMoveAngle + UnityEngine.Random.Range(-70f, 70f);
                    }

                    _eyeMoveAngle = Mathf.MoveTowardsAngle(_eyeMoveAngle, _eyeTurnTarget, udt * 110f);
                    float rad = _eyeMoveAngle * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                    _eyePos += dir * (175f * udt);
                    _eyePos.x = Mathf.Clamp(_eyePos.x, -830f, 830f);
                    _eyePos.y = Mathf.Clamp(_eyePos.y, -440f, 440f);

                    _eyeVisualAngle = Mathf.LerpAngle(_eyeVisualAngle, _eyeMoveAngle + 90f, Mathf.Clamp01(udt * 6f));
                    RectTransform ert = _eyeImage.rectTransform;
                    ert.anchoredPosition = _eyePos;
                    ert.localRotation = Quaternion.Euler(0f, 0f, _eyeVisualAngle);

                    _eyeAnimTimer += udt * 8f;
                    int f = Mathf.FloorToInt(_eyeAnimTimer) % 3;
                    _eyeImage.uvRect = new Rect(f / 3f, 0f, 1f / 3f, 1f);
                }
                else if (_eyeImage.gameObject.activeSelf)
                {
                    _eyeImage.gameObject.SetActive(false);
                }
            }

            if (_videoStarted && _videoObj != null && _videoObj.activeSelf)
            {
                if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
                {
                    StopFullscreenVideo();
                }
            }

            if (_fakeDeathObj != null && _fakeDeathTimer > 0f)
            {
                _fakeDeathTimer -= Time.unscaledDeltaTime;
                if (_fakeDeathTimer <= 0f) _fakeDeathObj.SetActive(false);
            }

            if (_bannerObj != null)
            {
                if (_bannerTimer > 0f)
                {
                    _bannerTimer -= Time.unscaledDeltaTime;
                    if (_bannerTimer <= 0f) _bannerObj.SetActive(false);
                }
                else if (_bannerObj.activeSelf)
                {
                    _bannerObj.SetActive(false);
                }
            }

            if (_nextTimerText != null)
            {
                if (showNextTimer && !votePanelOpen && nextEventSeconds < -1.5f)
                {
                    _nextTimerText.text = "RANDOMIZER: PAUSED";
                }
                else if (showNextTimer && !votePanelOpen && nextEventSeconds >= 0f)
                {
                    _nextTimerText.text = string.Format("NEXT EVENT: {0}s", Mathf.CeilToInt(nextEventSeconds));
                }
                else
                {
                    _nextTimerText.text = "";
                }
            }

            if (_activeListRoot == null) return;
            bool hasActive = showActiveList && activeList != null && activeList.Count > 0;
            _activeListRoot.gameObject.SetActive(hasActive);
            if (!hasActive) return;

            float targetY = votePanelOpen ? -316f : -42f;
            _activeListRoot.anchoredPosition = new Vector2(-28f, targetY);

            while (_activeRows.Count < activeList.Count)
            {
                _activeRows.Add(CreateActiveRow(_activeListRoot, _activeRows.Count));
            }

            for (int i = 0; i < _activeRows.Count; i++)
            {
                ActiveRowVisual row = _activeRows[i];
                if (i < activeList.Count)
                {
                    ActiveChallenge ac = activeList[i];
                    row.Root.SetActive(true);
                    row.NameText.text = ac.Def.DisplayName;
                    row.TimerText.text = string.Format("{0}s", Mathf.CeilToInt(ac.Remaining));
                    row.Accent.color = GetTierColor(ac.Def.Tier);
                }
                else
                {
                    row.Root.SetActive(false);
                }
            }
        }

        private ActiveRowVisual CreateActiveRow(Transform parent, int index)
        {
            ActiveRowVisual rv = new ActiveRowVisual();
            GameObject go = new GameObject("ActiveRow_" + index);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(0f, -(index * 32f));
            rt.sizeDelta = new Vector2(360f, 28f);

            Image bg = go.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.03f, 0.05f, 0.88f);
            bg.raycastTarget = false;

            CreateLineBorder(go.transform, "RowBorder", 1f, new Color(1f, 1f, 1f, 0.45f));

            GameObject acc = new GameObject("Accent");
            acc.transform.SetParent(go.transform, false);
            RectTransform accRt = acc.AddComponent<RectTransform>();
            accRt.anchorMin = new Vector2(0f, 0f);
            accRt.anchorMax = new Vector2(0f, 1f);
            accRt.pivot = new Vector2(0f, 0.5f);
            accRt.anchoredPosition = Vector2.zero;
            accRt.sizeDelta = new Vector2(6f, 0f);
            rv.Accent = acc.AddComponent<Image>();
            rv.Accent.raycastTarget = false;

            rv.NameText = CreateText("ActiveName", go.transform, "", 16, TextAlignmentOptions.Left, Color.white);
            RectTransform nRt = rv.NameText.rectTransform;
            nRt.anchorMin = new Vector2(0f, 0f);
            nRt.anchorMax = new Vector2(1f, 1f);
            nRt.offsetMin = new Vector2(14f, 1f);
            nRt.offsetMax = new Vector2(-54f, -1f);
            rv.NameText.enableWordWrapping = false;
            rv.NameText.overflowMode = TextOverflowModes.Ellipsis;
            rv.NameText.enableAutoSizing = true;
            rv.NameText.fontSizeMin = 11f;
            rv.NameText.fontSizeMax = 16f;

            rv.TimerText = CreateText("ActiveTimer", go.transform, "", 16, TextAlignmentOptions.Right, new Color(1f, 0.92f, 0.35f, 1f));
            RectTransform tRt = rv.TimerText.rectTransform;
            tRt.anchorMin = new Vector2(1f, 0f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.pivot = new Vector2(1f, 0.5f);
            tRt.anchoredPosition = new Vector2(-8f, 0f);
            tRt.sizeDelta = new Vector2(46f, 0f);

            rv.Root = go;
            return rv;
        }

        private static Color GetTierColor(ChallengeTier tier)
        {
            switch (tier)
            {
                case ChallengeTier.Buff: return new Color(0.25f, 0.92f, 0.42f, 1f);
                case ChallengeTier.Fun: return new Color(0.25f, 0.85f, 0.95f, 1f);
                case ChallengeTier.Easy: return new Color(0.55f, 0.9f, 0.35f, 1f);
                case ChallengeTier.Medium: return new Color(0.95f, 0.80f, 0.20f, 1f);
                case ChallengeTier.Hard: return new Color(0.95f, 0.42f, 0.15f, 1f);
                case ChallengeTier.Extreme: return new Color(0.95f, 0.15f, 0.25f, 1f);
                case ChallengeTier.Chaos: return new Color(0.82f, 0.28f, 0.95f, 1f);
                default: return Color.white;
            }
        }
    }
}
