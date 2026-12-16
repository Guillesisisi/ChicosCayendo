using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
public class Meta : MonoBehaviour
{
    [SerializeField] private string lobbyScene = "Lobby"; // nombre exacto de tu escena
    [SerializeField] private float delay = 3f;

    private bool finished; // evita que se active varias veces

    private void Start()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (finished || !other.transform.root.CompareTag("Player")) return;

        finished = true;
        StartCoroutine(GoToLobby());
    }

    private IEnumerator GoToLobby()
    {
        yield return new WaitForSeconds(delay);
        SceneManager.LoadScene(lobbyScene);
    }
}