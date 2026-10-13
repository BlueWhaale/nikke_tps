using UnityEngine;
namespace Blocks.Gameplay.Core
{
    public class Attachable : MonoBehaviour
    {
        public void Attach(AttachmentNode node)
        {
            transform.SetParent(node.transform, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            GetComponent<VisualComponentController>()?.SetEnabled(true);
        }
        public void Detach()
        {
            GetComponent<VisualComponentController>()?.SetEnabled(false);
            transform.SetParent(null, true);
        }
    }
}
