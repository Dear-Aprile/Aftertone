namespace Aftertone.Tools
{
    public interface ITool
    {
        string ToolId { get; }
        string DisplayName { get; }
        int SlotIndex { get; } // 0 = 1번키, 1 = 2번키 ...
        bool IsEquipped { get; }

        void OnEquip();
        void OnUnequip();
        void OnPrimaryUse();
        void OnSecondaryUse();
    }
}