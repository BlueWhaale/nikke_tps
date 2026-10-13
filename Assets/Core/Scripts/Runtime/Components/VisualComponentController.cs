using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace Blocks.Gameplay.Core
{
    public class VisualComponentController : MonoBehaviour
    {
        [Serializable]
        private class ComponentEntry
        {
            public UnityEngine.Object Component;
            public bool InvertEnabled;
            public float EnableDelay;
            public float DisableDelay;
        }

        [SerializeField] private bool StartEnabled = true;
        [SerializeField] private List<ComponentEntry> Components = new List<ComponentEntry>();

        private void Awake() => SetEnabled(StartEnabled);

        public void SetEnabled(bool value)
        {
            StopAllCoroutines();
            foreach (var entry in Components)
            {
                if (entry.Component == null) continue;
                bool enabled = entry.InvertEnabled ? !value : value;
                float delay = enabled ? entry.EnableDelay : entry.DisableDelay;
                if (delay > 0f) StartCoroutine(SetAfterDelay(entry.Component, enabled, delay));
                else SetComponentEnabled(entry.Component, enabled);
            }
        }

        private IEnumerator SetAfterDelay(UnityEngine.Object component, bool value, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (component != null) SetComponentEnabled(component, value);
        }

        private static void SetComponentEnabled(UnityEngine.Object component, bool value)
        {
            switch (component)
            {
                case Renderer renderer: renderer.enabled = value; break;
                case Collider collider: collider.enabled = value; break;
                case Behaviour behaviour: behaviour.enabled = value; break;
                case GameObject gameObject:
                    foreach (var renderer in gameObject.GetComponentsInChildren<Renderer>(true)) renderer.enabled = value;
                    foreach (var collider in gameObject.GetComponentsInChildren<Collider>(true)) collider.enabled = value;
                    break;
            }
        }
    }
}
