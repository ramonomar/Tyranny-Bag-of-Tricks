using BagOfTricks.Core;

namespace BagOfTricks.UI
{
    // Preserve the exact state on entry, including a pre-existing pause or input lock.
    internal sealed class MenuInput
    {
        private GameInput input;
        private UICamera camera;
        private TimeController paused;
        private bool inputDisabled, enabled, mouse, keyboard, controller;

        public void Capture()
        {
            input = GameInput.Instance;
            inputDisabled = GameInput.DisableInput;
            camera = UICamera.eventHandler;

            if (input != null)
                enabled = input.enabled;
            if (camera != null)
            {
                mouse = camera.useMouse;
                keyboard = camera.useKeyboard;
                controller = camera.useController;
            }

            var time = TimeController.Instance;
            if (Party.InGame && time != null && !time.Paused && time.CanPause)
            {
                paused = time;
                time.UiPaused = true;
            }

            GameInput.DisableInput = true;
            if (input != null)
                input.enabled = false;
            if (camera != null)
                camera.useMouse = camera.useKeyboard = camera.useController = false;
        }

        public void Release()
        {
            GameInput.DisableInput = inputDisabled;
            if (input != null)
                input.enabled = enabled;
            if (camera != null)
            {
                camera.useMouse = mouse;
                camera.useKeyboard = keyboard;
                camera.useController = controller;
            }
            if (paused != null)
                paused.UiPaused = false;
            input = null;
            camera = null;
            paused = null;
        }
    }
}
