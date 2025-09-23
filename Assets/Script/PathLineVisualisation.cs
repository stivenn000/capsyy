using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public class PathLineVisualisation : MonoBehaviour
{
    [SerializeField]
    private NavMeshAgent agent; // Assign your NavMeshAgent in the Inspector

    [SerializeField]
    private LineRenderer line;

    [SerializeField]
    private Slider navigationYOffset;

    private Vector3[] calculatedPathAndOffset;

    private void Update()
    {
        if (agent == null || agent.path == null || agent.path.corners.Length == 0)
        {
            line.positionCount = 0;
            return;
        }

        AddOffsetToPath(agent.path);
        AddLineOffset();
        SetLineRendererPositions();
    }

    private void AddOffsetToPath(NavMeshPath path)
    {
        calculatedPathAndOffset = new Vector3[path.corners.Length];
        for (int i = 0; i < path.corners.Length; i++)
        {
            calculatedPathAndOffset[i] = new Vector3(path.corners[i].x, transform.position.y, path.corners[i].z);
        }
    }

    private void AddLineOffset()
    {
        if (navigationYOffset != null && navigationYOffset.value != 0)
        {
            for (int i = 0; i < calculatedPathAndOffset.Length; i++)
            {
                calculatedPathAndOffset[i] += new Vector3(0, navigationYOffset.value, 0);
            }
        }
    }

    private void SetLineRendererPositions()
    {
        if (line != null && calculatedPathAndOffset != null)
        {
            line.positionCount = calculatedPathAndOffset.Length;
            line.SetPositions(calculatedPathAndOffset);
        }
    }
}


