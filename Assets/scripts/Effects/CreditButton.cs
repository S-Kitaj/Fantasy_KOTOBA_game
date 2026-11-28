using UnityEngine;
using UnityEngine.SceneManagement;

public class CreditButton : MonoBehaviour
{
    public void OpenCredit()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("credit");
    }
}