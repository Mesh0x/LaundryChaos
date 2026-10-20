using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class MopStand : MonoBehaviour
{
    [Header("Bağlantılar")]
    [Tooltip("Standın içindeki mop objesi")]
    [SerializeField] private MopTool mopTool;

    [Header("Ses")]
    [SerializeField] private AudioClip equipSfx;
    [SerializeField] private AudioClip unequipSfx;

    private Collider2D _col;
    private Camera _cam;

    private void Awake()
    {
        if (mopTool == null) mopTool = GetComponentInChildren<MopTool>();
        _col = GetComponent<Collider2D>();
        _cam = Camera.main;
    }

    private void Update()
    {
        // Kovaya sol tıklandığında (Elinde mop varken de kolayca algılasın)
        if (Input.GetMouseButtonDown(0))
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null || _col == null) return;

            Vector2 mouseWorld = _cam.ScreenToWorldPoint(Input.mousePosition);
            if (_col.OverlapPoint(mouseWorld))
            {
                ToggleMop();
            }
        }
    }

    public void ToggleMop()
    {
        if (mopTool == null) return;

        if (!mopTool.IsEquipped)
        {
            mopTool.Equip();
            PlaySound(equipSfx);
        }
        else
        {
            mopTool.Unequip();
            PlaySound(unequipSfx);
        }
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && Camera.main != null)
        {
            AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position, 0.7f);
        }
    }
}