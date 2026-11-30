using UnityEngine;
using UnityEngine.SceneManagement;

public class CambiarEscena : MonoBehaviour
{
    public void CambiarAescena(string nombreEscena)
    {
        SceneManager.LoadScene(nombreEscena);
    }
}