using RPSZombie.Input;
using RPSZombie.Visuals;
using TMPro;
using UnityEngine;

namespace RPSZombie.Items
{
    public sealed class ItemSlot : MonoBehaviour, IWorldClickTarget
    {
        [SerializeField] private ItemDefinition itemDefinition;
        [SerializeField] private ItemUseController itemUseController;
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Renderer selectionRenderer;
        [SerializeField] private VisualStateController visualStateController;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color normalColor = new Color(0.18f, 0.18f, 0.18f);
        [SerializeField] private Color selectedColor = new Color(0.7f, 0.05f, 0.03f);

        private MaterialPropertyBlock propertyBlock;

        public ItemDefinition ItemDefinition => itemDefinition;
        public bool IsConsumed { get; private set; }

        private void Awake()
        {
            RefreshLabel();
            SetSelected(false);
        }

        public void OnWorldClicked(PointerContext context)
        {
            if (itemUseController != null)
            {
                itemUseController.SelectSlot(this);
            }
        }

        public void Consume()
        {
            IsConsumed = true;
            SetSelected(false);
            if (visualRoot != null)
            {
                visualRoot.SetActive(false);
            }
        }

        public void Refill()
        {
            IsConsumed = false;
            if (visualRoot != null)
            {
                visualRoot.SetActive(true);
            }

            RefreshLabel();
        }

        public void SetSelected(bool selected)
        {
            if (visualStateController != null)
            {
                visualStateController.SetHoverAmount(selected ? 1f : 0f);
            }

            if (selectionRenderer != null)
            {
                propertyBlock ??= new MaterialPropertyBlock();
                selectionRenderer.GetPropertyBlock(propertyBlock);
                Color color = selected ? selectedColor : normalColor;
                propertyBlock.SetColor("_BaseColor", color);
                propertyBlock.SetColor("_Color", color);
                propertyBlock.SetFloat("_HoverAmount", selected ? 1f : 0f);
                selectionRenderer.SetPropertyBlock(propertyBlock);
            }
        }

        private void RefreshLabel()
        {
            if (label != null)
            {
                label.text = itemDefinition == null ? "Empty" : itemDefinition.DisplayName;
            }
        }

#if UNITY_EDITOR
        public void EditorConfigure(
            ItemDefinition definition,
            ItemUseController useController,
            GameObject configuredVisualRoot,
            Renderer configuredRenderer,
            TMP_Text configuredLabel)
        {
            itemDefinition = definition;
            itemUseController = useController;
            visualRoot = configuredVisualRoot;
            selectionRenderer = configuredRenderer;
            visualStateController = configuredVisualRoot == null ? null : configuredVisualRoot.GetComponentInChildren<VisualStateController>(true);
            label = configuredLabel;
            RefreshLabel();
        }
#endif
    }
}
