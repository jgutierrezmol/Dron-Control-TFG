using UnityEngine;

public enum ResourceKind
{
    Grain,
    Coal,
    Manufactured
}

public class ProductionMarker : MonoBehaviour
{
    public string pointId;
    public ResourceKind resource;
}