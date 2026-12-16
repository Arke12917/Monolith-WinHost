using UnityEngine;
using UnityEngine.EventSystems;

public class StandaloneInputModuleEx : StandaloneInputModule
{
    public PointerEventData GetLastPointerEventDataPublic(int id = -1)
    {
        return GetLastPointerEventData(id);
    }

    public PointerEventData GetTouchPointerEventDataPublic(Touch input, out bool pressed, out bool released)
    {
        return GetTouchPointerEventData(input, out pressed, out released);
    }
}
