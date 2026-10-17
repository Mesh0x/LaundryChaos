using UnityEngine;

public class MachineFeedback : MonoBehaviour
{
    private Vector3 _originalScale;
    private float _timer = 1f;
    private float _punchDuration = 0.2f; 

    private void Start()
    {
        _originalScale = transform.localScale;
    }

    private void Update()
    {
        if (_timer < _punchDuration)
        {
            _timer += Time.deltaTime;
            float progress = _timer / _punchDuration;

            float scaleEffect = Mathf.Sin(progress * Mathf.PI) * 0.15f; 
            
            transform.localScale = new Vector3(
                _originalScale.x + scaleEffect, 
                _originalScale.y + scaleEffect, 
                _originalScale.z
            );
        }
        else
        {
            transform.localScale = _originalScale;
        }
    }

    public void PlayPunchEffect()
    {
        _timer = 0f; 
    }
}