using System.Collections.Generic;
using UnityEngine;
using TMPro;

[System.Serializable]
public struct ResourceTextBinding
{
    public Ressources resourceType;
    public TMP_Text amountText;
    [Tooltip("Optional: z.B. 'Holz: ' (leer lassen, wenn nur die Zahl angezeigt werden soll)")]
    public string prefix;
}

public class ResourceUI : MonoBehaviour
{
    [Header("Ressourcen-Textfelder zuweisen")]
    public List<ResourceTextBinding> resourceDisplays = new List<ResourceTextBinding>();

    private void OnEnable()
    {
        if (Manager.Instance != null)
        {
            Manager.Instance.OnResourcesChanged += RefreshUI;
        }
    }

    private void OnDisable()
    {
        if (Manager.Instance != null)
        {
            Manager.Instance.OnResourcesChanged -= RefreshUI;
        }
    }

    private void Start()
    {
        // Falls Manager in Start() erst die Startressourcen setzt, beim nächsten Frame & direkt aktualisieren
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (Manager.Instance == null) return;

        foreach (ResourceTextBinding binding in resourceDisplays)
        {
            if (binding.amountText != null)
            {
                int currentAmount = Manager.Instance.GetResource(binding.resourceType);
                binding.amountText.text = $"{binding.prefix}{currentAmount}";
            }
        }
    }
}