using UnityEngine;

namespace AnomalyCorridor
{
    /// <summary>
    /// 场景可交互对象基类。
    /// </summary>
    public abstract class InteractableBase : MonoBehaviour
    {
        public string promptText = "交互";

        public virtual bool CanInteract() => true;
        public abstract void Interact(GameObject interactor);

        public virtual string GetPromptText() => promptText;
    }
}
