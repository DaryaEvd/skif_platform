using TMPro;
using UnityEngine;

public class SetAllTextSize : MonoBehaviour
{
    [SerializeField] private float fontSize = 25f;

    // Sets one font size for every TMP text object in the scene.
    private void Start()
    {
        TMP_Text[] texts = FindObjectsOfType<TMP_Text>(true);

        foreach (TMP_Text text in texts)
        {
            text.fontSize = fontSize;
        }
    }
}
