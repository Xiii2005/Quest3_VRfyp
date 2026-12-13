using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class ScenePortal : MonoBehaviour
{
    public BoxCollider portalZone;
    public Transform playerHead;
    public string targetScene = "RelaxedForest";
    [SerializeField] private ExperienceSceneLoader sceneLoader;

    private bool loading;

    private void Update()
    {
        if (loading || playerHead == null || portalZone == null)
            return;

        if (!portalZone.enabled || !portalZone.gameObject.activeInHierarchy)
            return;

        Vector3 headPosition = playerHead.position;
        Vector3 nearestPoint = portalZone.ClosestPoint(headPosition);

        if ((nearestPoint - headPosition).sqrMagnitude > 0.0001f)
            return;

        if (!Application.CanStreamedLevelBeLoaded(targetScene))
        {
            Debug.LogError(
                $"Scene '{targetScene}' is missing from the enabled Scene List.",
                this);
            enabled = false;
            return;
        }

        if (sceneLoader != null)
        {
            sceneLoader.StartScene(targetScene);
            loading = sceneLoader.IsLoading;
        }
        else
        {
            loading = true;
            SceneManager.LoadSceneAsync(targetScene, LoadSceneMode.Single);
        }
    }
}
