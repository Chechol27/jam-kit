using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JamKit.Actors.Input
{
    [DefaultExecutionOrder(-9)]
    [RequireComponent(typeof(PlayerInput))]
    public sealed class ActorInputListener : ActorComponent
    {
        private PlayerInput playerInput;

        private PlayerInput PlayerInput
        {
            get
            {
                if (playerInput == null)
                {
                    playerInput = GetComponent<PlayerInput>();
                }

                return playerInput;
            }
        }

        public void RegisterAction(string actionName, Action<InputAction.CallbackContext> action, InputRegistrationFlags flags = InputRegistrationFlags.All)
        {
            if(flags.HasFlag(InputRegistrationFlags.Started))
                PlayerInput.actions.FindAction(actionName).started += action;
            if(flags.HasFlag(InputRegistrationFlags.Performed))
                PlayerInput.actions.FindAction(actionName).performed += action;
            if(flags.HasFlag(InputRegistrationFlags.Cancelled))
                PlayerInput.actions.FindAction(actionName).canceled += action;
        }

        public void UnregisterAction(string actionName, Action<InputAction.CallbackContext> action, InputRegistrationFlags flags = InputRegistrationFlags.All)
        {
            if(flags.HasFlag(InputRegistrationFlags.Started))
                PlayerInput.actions.FindAction(actionName).started -= action;
            if(flags.HasFlag(InputRegistrationFlags.Performed))
                PlayerInput.actions.FindAction(actionName).performed -= action;
            if(flags.HasFlag(InputRegistrationFlags.Cancelled))
                PlayerInput.actions.FindAction(actionName).canceled -= action;
        }

        public bool HasAction(string actionName)
        {
            return PlayerInput.actions.FindAction(actionName) != null;
        }
    }
}
