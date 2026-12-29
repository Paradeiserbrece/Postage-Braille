using System;
using System.Collections.Generic;
using UI;
using UnityEngine;
using UnityEngine.InputSystem;
using Utility;
using Braille;

namespace IO
{
    public class ActionRebinder:MonoBehaviour
    {
        private bool _rebinding = false;
        private UILayer _actionLayer;
        
        private InputActionsPanel _inputActionsPanel;
        
        private InputActionRebindingExtensions.RebindingOperation _rebindingOperation;

        private int _actionLayerIndex = -1;
        
        private Dictionary<string, InputActionMap> _rebindableActionMaps = new();
        
        public static ActionRebinder Instance;
        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            _rebindableActionMaps.Add("Navigation", MultimodalInputManager.Instance.Actions.Navigation);
            _rebindableActionMaps.Add("BrailleSettings", MultimodalInputManager.Instance.Actions.BrailleSettings);
            _rebindableActionMaps.Add("PerkinsBrailler", MultimodalInputManager.Instance.Actions.PerkinsBrailer);
        }

        public void SpecifyInputActionsPanel(InputActionsPanel panel)
        {
            _inputActionsPanel = panel;
        }

        public void ReListAllActions()
        {
            if (_inputActionsPanel == null)
            {
                Debug.LogWarning("no InputActionsPanel found");
                return;
            }
            
            ListActions(_inputActionsPanel.currentlyDisplayedActionMap);
        }

        public void ListActions(String actionMapName)
        {
            if (!_rebindableActionMaps.ContainsKey(actionMapName))
            {
                Debug.LogError($"ActionMap {actionMapName} not found");
                return;
            }
            ListActions(_rebindableActionMaps[actionMapName]);
        }

        /// <summary>
        /// Adds a FocusableRebindOption for each action in the passed InputActionMap. 
        /// </summary>
        /// <param name="actionMap"></param>
        public void ListActions(InputActionMap actionMap)
        {
            if (_inputActionsPanel == null)
            {
                Debug.LogWarning("no InputActionsPanel found");
                return;
            }

            if (actionMap == null)
            {
                Debug.LogWarning("ActionMap is null");
                return;
            }
            
            _inputActionsPanel.ClearAll();
            
            List<Focusable> buttons = new List<Focusable>();
            
            foreach (InputAction inputAction in actionMap)
            {
                if (inputAction.bindings.Count > 0)
                {
                    var button = _inputActionsPanel.AddButton(inputAction, RebindAction);
                    buttons.Add(button);
                }
            }
            if (_actionLayerIndex >= 0) SceneControl.Instance.settingsUI.RemoveLayer(_actionLayerIndex);
            _actionLayer = new UILayer("ActionLayer", buttons);
            
            //Canvas.ForceUpdateCanvases();
            _inputActionsPanel.currentlyDisplayedActionMap = actionMap;
            _inputActionsPanel.ScrollToTop();
            
            _actionLayerIndex = SceneControl.Instance.settingsUI.AddLayer(_actionLayer);
        }
        
        

        public void RebindAction(InputAction inputAction, FocusableRebindOption button)
        {
            if(!_rebinding)
            {
                _rebinding = true;
                IOEventManager.AssistiveOutput("Neuen Knopf drücken", AssistiveOutput.OutputType.Both);
                
                inputAction.Disable();
                Debug.Log("disableing worked: " );
                button.SetBindingText("Click any button");
                _rebindingOperation =
                    inputAction.PerformInteractiveRebinding().OnComplete(operation => RebindCompleted(inputAction, button)).Start();
            }
        }
        private void RebindCompleted(InputAction inputAction, FocusableRebindOption button)
        {
            _rebindingOperation.Dispose();
            button.SetBindingText(inputAction.bindings[0].effectivePath);
            inputAction.Enable();
            _rebinding = false;
            IOEventManager.AssistiveOutput("Neuer knopf ist " + inputAction.bindings[0].effectivePath, AssistiveOutput.OutputType.Both);

            SaveRebinds();
        }
        
        public static void SaveRebinds()
        {
            var rebinds = MultimodalInputManager.Instance.Actions.SaveBindingOverridesAsJson();
            PlayerPrefs.SetString("Rebinds", rebinds);
            PlayerPrefs.Save();
        }

        public static void LoadRebinds()
        {
            var rebinds = PlayerPrefs.GetString("Rebinds");
            if (!string.IsNullOrEmpty(rebinds))
            {
                MultimodalInputManager.Instance.Actions.LoadBindingOverridesFromJson(rebinds);
            }
        }
        
        public void ResetRebinds()
        {
            MultimodalInputManager.Instance.Actions.RemoveAllBindingOverrides();
            PlayerPrefs.DeleteKey("Rebinds");

            PlayerPrefs.Save();
            ReListAllActions();
        }
    }
}

