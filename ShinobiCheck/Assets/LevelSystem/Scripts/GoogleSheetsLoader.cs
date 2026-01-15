using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json.Linq;

public class GoogleSheetsLoader : MonoBehaviour
{
    public string sheetId;
    public string apiKey;

    IEnumerator Start()
    {
        string url = $"https://sheets.googleapis.com/v4/spreadsheets/{sheetId}?includeGridData=true&key={apiKey}";

        UnityWebRequest request = UnityWebRequest.Get(url);
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError(request.downloadHandler.text);
        }
        else
        {
            Debug.Log("SUCCESS: Sheet connected!");
            Debug.Log(request.downloadHandler.text);
        }
    }
}

