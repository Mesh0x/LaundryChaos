using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))] // Mouse ile tıklayabilmek için şart
public class GarageDoor : MonoBehaviour
{
    public static GarageDoor Instance { get; private set; }

    [Header("Sprite veya Hareket")]
    [SerializeField] private SpriteRenderer doorRenderer;
    [SerializeField] private Sprite doorClosedSprite;
    [SerializeField] private Sprite doorOpenSprite;
    [SerializeField] private AudioSource doorAudio;

    private bool _isOpen = false;
    public bool IsOpen => _isOpen;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    /// <summary>
    /// Oyuncu kapıya mouse ile tıkladığında manuel açılışı tetikler.
    /// Otomatik kapı yeteneği yoksa araba bu açılışı bekler.
    /// </summary>
    private void OnMouseDown()
    {
        if (!_isOpen)
        {
            StartCoroutine(OpenDoorRoutine());
        }
    }

    public IEnumerator OpenDoorRoutine()
    {
        if (_isOpen) yield break;
        if (doorAudio != null) doorAudio.Play();

        yield return new WaitForSeconds(0.35f); // Kapı kalkma sesi / beklemesi
        if (doorRenderer != null && doorOpenSprite != null)
        {
            doorRenderer.sprite = doorOpenSprite;
        }
        _isOpen = true;
    }

    public IEnumerator CloseDoorRoutine()
    {
        if (!_isOpen) yield break;
        if (doorAudio != null) doorAudio.Play();

        yield return new WaitForSeconds(0.35f);
        if (doorRenderer != null && doorClosedSprite != null)
        {
            doorRenderer.sprite = doorClosedSprite;
        }
        _isOpen = false;
    }
}