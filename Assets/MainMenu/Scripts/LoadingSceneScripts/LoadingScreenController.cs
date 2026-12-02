using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;


public class LoadingScreenController : MonoBehaviour
{
    [SerializeField] private Slider loadingSlider;
    [SerializeField] private float loadingDuration = 5f;

    private void Start()
    {
        loadingSlider.value = 0f;
        StartCoroutine(FillLoadingBar());
    }

    private IEnumerator FillLoadingBar()
    {
        float elapsedTime = 0f;

        while (elapsedTime < loadingDuration)
        {
            elapsedTime += Time.deltaTime;

            loadingSlider.value = elapsedTime / loadingDuration;

            yield return null;
        }

        loadingSlider.value = 1f;

        SceneManager.LoadScene("MainMenu");
    }
}
