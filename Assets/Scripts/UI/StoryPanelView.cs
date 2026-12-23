using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LostInFolds.UI
{
    /// <summary>
    /// Displays the 3 opening story panels and 1 closing panel (Tier A) with Next/Skip buttons.
    /// Keyboard operable with Enter or Space.
    /// </summary>
    public class StoryPanelView : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private GameObject panelRoot;

        [Header("UI Elements")]
        [SerializeField] private Text panelIndexText;
        [SerializeField] private Text bodyText;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button skipButton;

        [Header("Tier A Story Copy (no em dashes)")]
        [SerializeField] private string[] openingPanels =
        {
            "A sudden derailment throws Kimi into an abandoned sketchbook called Reamfall.",
            "The pages are fading fast. Something white is erasing the world from the back.",
            "Retrieve the lost component ahead, carry Paper back, and outrun The Eraser."
        };

        [SerializeField] private string[] closingPanels =
        {
            "With the component restored, Reamfall holds its ink for another day. Kimi steps forward, ready for the next page."
        };

        private string[] _activePanels;
        private int _currentIndex;
        private bool _isClosingMode;
        private bool _isVisible;

        public bool IsVisible => _isVisible;
        public event Action OnOpeningStoryFinished;
        public event Action OnClosingStoryFinished;

        private void Awake()
        {
            if (nextButton != null)
            {
                nextButton.onClick.AddListener(AdvancePanel);
            }

            if (skipButton != null)
            {
                skipButton.onClick.AddListener(SkipStory);
            }
        }

        private void Update()
        {
            if (!_isVisible || Keyboard.current == null)
            {
                return;
            }

            if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                AdvancePanel();
            }
        }

        private void OnDestroy()
        {
            if (nextButton != null)
            {
                nextButton.onClick.RemoveListener(AdvancePanel);
            }

            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(SkipStory);
            }
        }

        public void ShowOpeningStory()
        {
            _isClosingMode = false;
            _activePanels = openingPanels;
            _currentIndex = 0;
            SetVisible(true);
            RenderCurrentPanel();
        }

        public void ShowClosingStory()
        {
            _isClosingMode = true;
            _activePanels = closingPanels;
            _currentIndex = 0;
            SetVisible(true);
            RenderCurrentPanel();
        }

        public void AdvancePanel()
        {
            if (!_isVisible)
            {
                return;
            }

            if (_activePanels == null || _currentIndex >= _activePanels.Length - 1)
            {
                FinishStory();
                return;
            }

            _currentIndex++;
            RenderCurrentPanel();
        }

        public void SkipStory()
        {
            if (!_isVisible)
            {
                return;
            }

            FinishStory();
        }

        public void Hide()
        {
            SetVisible(false);
        }

        private void RenderCurrentPanel()
        {
            if (_activePanels == null || _activePanels.Length == 0)
            {
                FinishStory();
                return;
            }

            if (panelIndexText != null)
            {
                panelIndexText.text = $"Panel {_currentIndex + 1} / {_activePanels.Length}";
            }

            if (bodyText != null)
            {
                bodyText.text = _activePanels[_currentIndex];
            }

            if (nextButton != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(nextButton.gameObject);
            }
        }

        private void FinishStory()
        {
            SetVisible(false);

            if (_isClosingMode)
            {
                OnClosingStoryFinished?.Invoke();
            }
            else
            {
                OnOpeningStoryFinished?.Invoke();
            }
        }

        private void SetVisible(bool visible)
        {
            _isVisible = visible;
            if (panelRoot != null)
            {
                panelRoot.SetActive(visible);
            }
            else
            {
                gameObject.SetActive(visible);
            }
        }
    }
}
