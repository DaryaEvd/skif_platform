using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace BeamSlitBlockMonochromaticBeam
{
    public class ClearTextAndHideTests
    {
        [Test]
        public void ButtonClick_ClearsText_And_HidesObject()
        {
            // Создаём объекты
            GameObject mainObject = new GameObject();
            GameObject targetObject = new GameObject();

            // Компоненты
            var script = mainObject.AddComponent<ClearTextAndHide>();
            var button = mainObject.AddComponent<Button>();

            GameObject textObject = new GameObject();
            var text = textObject.AddComponent<TextMeshProUGUI>();

            // Начальные значения
            text.text = "HELLO";
            targetObject.SetActive(true);

            // Заполняем private поля
            typeof(ClearTextAndHide)
                .GetField("targetText",
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance)
                .SetValue(script, text);

            typeof(ClearTextAndHide)
                .GetField("targetObject",
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance)
                .SetValue(script, targetObject);

            typeof(ClearTextAndHide)
                .GetField("applyButton",
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance)
                .SetValue(script, button);

            // Вызываем Start
            script.SendMessage("Start");

            // Клик
            button.onClick.Invoke();

            // Проверки
            Assert.AreEqual("", text.text);
            Assert.IsFalse(targetObject.activeSelf);
        }
    }
}