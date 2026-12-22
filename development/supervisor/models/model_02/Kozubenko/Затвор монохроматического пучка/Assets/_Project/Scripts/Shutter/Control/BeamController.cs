using UnityEngine;

/// <summary>
/// Простая демонстрационная логика видимости пучка.
/// Показывает или скрывает объект пучка по близости шторки к закрытому положению.
/// </summary>
/// <remarks>
/// Компонент оставлен как упрощенный визуальный слой. Для общего цифрового двойника
/// предпочтительно заменить его связкой BeamModel + BeamVisualizer.
/// </remarks>
public class BeamController : MonoBehaviour
{
    [Header("References")]
    /// <summary>
    /// Визуальный исполнитель, положение которого используется для оценки перекрытия пучка.
    /// </summary>
    public BladeController bladeController;

    /// <summary>
    /// GameObject визуального представления пучка.
    /// </summary>
    public GameObject beamObject;

    [Header("Logic")]
    [Tooltip("Считаем затвор закрытым, если шторка ближе этого расстояния к closedPoint.")]
    /// <summary>
    /// Допуск расстояния до закрытого положения, при котором пучок считается перекрытым.
    /// </summary>
    public float closedEpsilon = 0.001f;

    private void Update()
    {
        if (bladeController == null || beamObject == null) return;
        if (bladeController.blade == null || bladeController.closedPoint == null) return;

        float distToClosed = Vector3.Distance(
            bladeController.blade.position,
            bladeController.closedPoint.position
        );

        bool isClosed = distToClosed <= closedEpsilon;

        beamObject.SetActive(!isClosed);
    }
}
