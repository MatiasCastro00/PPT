using UnityEngine;

namespace RPSZombie.Rendering
{
    [DisallowMultipleComponent]
    public sealed class HorrorVisualLayerTag : MonoBehaviour
    {
        [SerializeField] private HorrorVisualLayer visualLayer = HorrorVisualLayer.Environment;
        [SerializeField] private bool applyToChildren = true;
        [SerializeField] private bool applyOnValidate = true;

        public HorrorVisualLayer VisualLayer
        {
            get => visualLayer;
            set
            {
                visualLayer = value;
                ApplyLayer();
            }
        }

        [ContextMenu("Apply Horror Visual Layer")]
        public void ApplyLayer()
        {
            string layerName = HorrorVisualLayerNames.GetLayerName(visualLayer);
            int layer = LayerMask.NameToLayer(layerName);
            if (layer < 0)
            {
                Debug.LogWarning("Missing Unity layer '" + layerName + "'. Use Tools/RPS Zombie/URP Horror/Create Materials And Layers.");
                return;
            }

            if (applyToChildren)
            {
                Transform[] children = GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < children.Length; i++)
                {
                    children[i].gameObject.layer = layer;
                }
            }
            else
            {
                gameObject.layer = layer;
            }
        }

        private void OnValidate()
        {
            if (applyOnValidate)
            {
                ApplyLayer();
            }
        }
    }
}
