using UnityEngine;

public class Antorcha : MonoBehaviour
{
    void Start()
    {
        GetComponent<Animator>().Play("Play");
    }
}
