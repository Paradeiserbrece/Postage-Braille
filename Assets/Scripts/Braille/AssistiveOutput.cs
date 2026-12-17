using System;
using System.Collections;
using System.Threading.Tasks;
using DavyKager;
using IO;
using Settings;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

// Tolk accessibility wrapper

/*  Contains all functionality for screenreader output (braille and/or audio). */

namespace Braille
{
    public class AssistiveOutput : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI visualOutputText;
        
        public string CurrentVisualOutputText => visualOutputText == null ? "" : visualOutputText.text;

        private const float FontCharacterWidth = 0.63197183098591549295774647887324f;
        private string _resetTextPos;
        private string _startTextScrolling;

        private static InputAction _anyKey;

        public enum OutputType
        {
            Both = 0,
            Speak = 1,
            Braille = 2,
        }

        private void Awake()
        {
            IOEventManager.AssistiveOutput += Output;
            IOEventManager.DefaultOutput += OnDefaultOutput;
        }

        private Vector2 endTextPosX;
        private Vector2 defaultTextPosX;

        public void Start()
        {
            Tolk.Load();
            Debug.Log("Querying for the active screen reader driver ...");

            var reader = Tolk.DetectScreenReader();
            if (reader != null)
                Debug.Log("The active screen reader driver is: " + reader + ".");
            else
                Debug.Log("None of the supported screen readers is running.");

            if (Tolk.HasSpeech())
                Debug.Log("This screen reader driver supports speech.");

            if (Tolk.HasBraille())
                Debug.Log("This screen reader driver supports braille.");

            defaultTextPosX = endTextPosX = visualOutputText.transform.localPosition;
            _anyKey = MultimodalInputManager.Instance.Actions.Constants.any;
        }

        private void Update()
        {
            MoveAssistiveOutputTextToEndPos();
        }

        public void OnDestroy()
        {
            IOEventManager.AssistiveOutput -= Output;
            Tolk.Unload();
        }

        /// <summary>
        /// Enables Output being specified as action in focusableMenuButtons, outputs both braille and speech if available.
        /// </summary>
        /// <param name="text"></param>
        public void OnDefaultOutput(string text)
        {
            Output(text, SettingsManager.Settings.StandardOutputType);
        }

        // <summary>
        // Output text by using the connected screen reader.
        // </summary>
        // <param name="text">The text to output.</param>
        // <param name="type">If the text is supposed to be output in speech, in braille, or both.</param>
        public void Output(string text, OutputType type)
        {
            visualOutputText.text = "";
            Debug.Log("Tolk Output (" + type + "): " + text);

            Tolk.Silence();
            switch (type)
            {
                case OutputType.Braille:
                    visualOutputText.text = "Braille wird nicht vorgelesen.";
                    Tolk.Braille(text);
                    if (SettingsManager.Settings.AdditionalAudioOutput) Tolk.Speak("Braille wird nicht vorgelesen.");
                    break;
                case OutputType.Speak:
                    visualOutputText.text = text;
                    Tolk.Speak(text);
                    break;
                case OutputType.Both:
                    visualOutputText.text = text;
                    Tolk.Output(text);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }

            visualOutputText.transform.localPosition = defaultTextPosX;
            _scrollText = false;
            
            _textScrollingStartTime = Time.time;
            StartCoroutine(StartTextScrolling());
            CalculateOutputTextPos();
        }


        /// <summary>
        /// Calculates the endposition of <see cref="visualOutputText"/> based on _text.text.length, the fontsize and the
        /// <see cref="FontCharacterWidth"/> such that the last character of _text.text is just visible in the TextMeshProUGUI
        ///
        /// If the text is not overflowing its boundaries, <see cref="endTextPosX"/> is set to <see cref="defaultTextPosX"/>
        /// </summary>
        private void CalculateOutputTextPos()
        {
            if (visualOutputText.rectTransform.sizeDelta.x < FontCharacterWidth * visualOutputText.text.Length * visualOutputText.fontSize)
            {
                // Overflowing
                endTextPosX = new Vector2(
                    Math.Abs(visualOutputText.rectTransform.sizeDelta.x) - FontCharacterWidth * visualOutputText.fontSize * visualOutputText.text.Length,
                    visualOutputText.transform.localPosition.y);
            }
            else
            {
                endTextPosX = defaultTextPosX;
            }
        }

        private bool _resettingToDefaultPosition = false;
        private bool _scrollText = false;

        //TODO: Put all the text related stuff in its own mono-behaviour so assistive output doesnt handle the text position
        private void MoveAssistiveOutputTextToEndPos()
        {
            // If we reset to the default position, we wait for _textResetDelay seconds until we reset.
            // we do not have to move the text anymore that time 
            if (_resettingToDefaultPosition || !_scrollText) return;
            
            if (Vector2.Distance(visualOutputText.transform.localPosition, endTextPosX) > 0.1f)
            {
                visualOutputText.transform.localPosition = 
                    Vector2.MoveTowards(visualOutputText.transform.localPosition, endTextPosX, SettingsManager.Settings.TextScrollSpeed * Time.deltaTime);
            }
            else
            {
                _resettingToDefaultPosition = true;
                _scrollText = false;
                _textResetDelayStartTime = Time.time;
                StartCoroutine(ResetTextPos());
            }
        }

        private float _textScrollingStartTime;
        private IEnumerator StartTextScrolling()
        {
            yield return new WaitUntil(() => (Time.time >= (_textScrollingStartTime + SettingsManager.Settings.TextScrollDelay)));
            _scrollText = true;
        }

        private float _textResetDelayStartTime;
        
        private IEnumerator ResetTextPos()
        {
            yield return new WaitUntil(() => (Time.time >= (_textResetDelayStartTime + SettingsManager.Settings.TextResetDelay)));
            
            visualOutputText.transform.localPosition = defaultTextPosX;
            _resettingToDefaultPosition = false;

            _textScrollingStartTime = Time.time;
            StartCoroutine(StartTextScrolling());
        }

        private const float TimePerCharacter = 0.08f;

        /// <summary>
        /// Waits <see cref="TimePerCharacter"/> seconds per character of the given string before invoking the action
        /// If <see cref="Tolk"/> does not detect a screen reader, it will immediately invoke the action instead
        /// </summary>
        /// <param name="action">The action to be executed after assistive output has finished speaking</param>
        /// <param name="text">The text that is being spoken, needed to calculate speaking time for <see cref="Tolk"/></param>
        public static async Task WaitForSpeakingToFinish(Action action, string text, float timePerCharacter = TimePerCharacter)
        {
            if (Tolk.DetectScreenReader() == null)
            {
                action?.Invoke();
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(TimePerCharacter * text.Length));
            action?.Invoke();
        }
        
        /// <summary>
        /// Waits for any key to be pressed and then invokes the given action
        /// </summary>
        /// <param name="action">the action to be invoked</param>
        /// <returns></returns>
        public static async Awaitable WaitForKeyDown(Action action)
        {
            await Awaitable.NextFrameAsync();
            while(!_anyKey.WasPressedThisFrame())
            {
                await Awaitable.NextFrameAsync();
            }
            action.Invoke();
        }
    }
}
