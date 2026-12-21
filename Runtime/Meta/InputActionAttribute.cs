using System;

namespace JamKit.Actors.Input
{
    /// <summary>
    /// Implicit registration decorator for methods that need to listen to input, only valid inside Actor Components
    /// TODO: Roslyn Analyzer to enforce rules
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, Inherited = true)]
    public class InputActionAttribute : Attribute
    {
        private string actionName;
        private InputRegistrationFlags registrationFlags;
        public InputActionAttribute(string actionName, InputRegistrationFlags registrationFlags)
        {
            this.actionName = actionName;
            this.registrationFlags = registrationFlags;
        }

        public string ActionName => actionName;

        public InputRegistrationFlags RegistrationFlags => registrationFlags;
    }
}
