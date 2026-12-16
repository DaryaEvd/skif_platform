using UnityEngine;

public class TwinObjectData : MonoBehaviour
{
    public string objectId;
    public string displayName;
    [TextArea(3, 8)]
    public string description;

    public string ObjectId
    {
        get
        {
            if (string.IsNullOrWhiteSpace(objectId))
                objectId = gameObject.name;

            return objectId;
        }
    }

    // Keeps default ids and labels aligned with the object name in the editor.
    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(objectId))
            objectId = gameObject.name;

        if (string.IsNullOrWhiteSpace(displayName))
            displayName = gameObject.name;
    }
}
