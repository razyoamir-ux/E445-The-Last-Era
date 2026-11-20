using UnityEngine;

public class E445Bootstrap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        if (FindObjectOfType<E445Bootstrap>() != null) return;
        GameObject root = new GameObject("E445 Application");
        root.AddComponent<E445Bootstrap>();
        DontDestroyOnLoad(root);
    }
    private void Awake()
    {
        E445Settings.ApplyLaunchArguments();
        E445Settings.ApplyQuality();
        if (FindObjectOfType<E445Audio>() == null) new GameObject("E445 Audio").AddComponent<E445Audio>();
        if (FindObjectOfType<E445Menu>() == null) gameObject.AddComponent<E445Menu>();
    }
}
