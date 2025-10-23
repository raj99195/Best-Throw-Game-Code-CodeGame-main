using Cysharp.Threading.Tasks;
using FunticoSDK.Runtime.Scripts;
using FunticoSDK.Runtime.Scripts.Models;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Exception = System.Exception;
using TMPro;
using System.Collections.Generic;
using UnityEngine.Networking;

public class GameInitializer : MonoBehaviour
{
    public static GameInitializer Instance { get; private set; }

    [SerializeField] private string authClientId;
    [SerializeField] private Env env = Env.sandbox;
    [SerializeField] private string firstScene;
    [SerializeField] private string secondScene;

    [Header("UI References")]
    [SerializeField] private Transform leaderboardParent;
    [SerializeField] private GameObject playerEntryPrefab;
    [SerializeField] private Sprite defaultPhoto;
    [SerializeField] private TextMeshProUGUI userNameText;
    [SerializeField] private TextMeshProUGUI userIDText;
    [SerializeField] private TextMeshProUGUI scoreText;

    private readonly List<GameObject> spawnedEntries = new();
    [CanBeNull] private static FunticoUser userName = null;
    private void Start()
    {
        Instance = this;

        if (userName == null)
        {
            FunticoManager.Instance.Init(authClientId, env.ToString());
            ChangeSceneIfSingedIn().Forget();
            return;
        }

        userNameText.text = userName.UserName;
        userIDText.text = userName.UserId;
    }

    #region  SIGN_IN
    public void SingIn()
    {
        SignInAsync().Forget();
    }

    public async UniTask SignInAsync()
    {
        try
        {
            Debug.LogError("SignIn called.");
            await FunticoManager.Instance.SignInAsync();
        }
        catch (Exception ex)
        {
            Debug.LogError($"Couldnt signIn: {ex.Message}");
        }
    }


    private async UniTask ChangeSceneIfSingedIn()
    {
        try
        {
            Debug.LogError("GetUserInfoAsync called.");
            userName = await FunticoManager.Instance.GetUserInfoAsync();
            SceneManager.LoadScene(secondScene);
        }
        catch (Exception)
        {
            Debug.Log("User is not logged in");
        }

    }

    #endregion

    #region SEND_SCORE

    public void SendScore()
    {
        Debug.LogError("SaveScore called.");
        if (int.TryParse(scoreText.text, out int score))
        {
            SendScoreAsync(score).Forget();
        }
    }

    public void GetLeaderboard()
    {
        Debug.LogError("GetLeaderboard called.");
        FetchLeaderboard().Forget();
    }

    private async UniTask FetchLeaderboard()
    {
        foreach (var entry in spawnedEntries)
            Destroy(entry);
        spawnedEntries.Clear();

        var entries = await FunticoManager.Instance.GetLeaderboardAsync();
        if (entries == null || entries.Count == 0)
        {
            Debug.LogWarning("No leaderboard data found.");
            return;
        }

        int count = Mathf.Min(entries.Count, 10);

        for (int i = 0; i < count; i++)
        {
            var entry = entries[i];
            var newEntry = Instantiate(playerEntryPrefab, leaderboardParent);
            var data = newEntry.GetComponent<PlayerData>();

            data.RankText.text = $"#{entry.Place}";
            data.NameText.text = entry.User?.Username ?? "Unknown";
            data.ScoreText.text = entry.Score.ToString();

            // Load profile image if available
            string photoUrl = entry.User?.ProfilePictureUrl;
            if (!string.IsNullOrEmpty(photoUrl))
            {
                await LoadImageAsync(data.ProfileImage, photoUrl);
            }
            else
            {
                // Optional: Set a default sprite if photo not found
                data.ProfileImage.sprite = defaultPhoto;
            }

            spawnedEntries.Add(newEntry);
        }
    }

    private async UniTask LoadImageAsync(Image targetImage, string url)
    {
        using var request = UnityWebRequestTexture.GetTexture(url);
        await request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            var texture = DownloadHandlerTexture.GetContent(request);
            var sprite = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f)
            );
            targetImage.sprite = sprite;
        }
        else
        {
            Debug.LogWarning($"Failed to load image: {url}");
        }
    }

    private async UniTask SendScoreAsync(int score)
    {
        await FunticoManager.Instance.SaveScoreAsync(score);
        //FunticoManager.ShowAlert("Score saved successfully!");
    }
    #endregion

    #region SIGN_OUT

    public void SignOut()
    {
        Debug.LogError("SignOut called.");
        FunticoManager.Instance.DoSignOut();
        SceneManager.LoadScene(firstScene);
    }

    #endregion
}