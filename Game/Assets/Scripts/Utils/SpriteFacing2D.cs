using UnityEngine;

namespace Lunina.Utils
{
    /// <summary>
    /// Flips a character sprite to face its horizontal movement direction (read from the Rigidbody2D).
    /// Set <see cref="artFacesRight"/> to match which way the source drawing looks.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class SpriteFacing2D : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer sprite;
        [SerializeField] private bool artFacesRight = true;
        [SerializeField] private float threshold = 0.1f;

        private Rigidbody2D _body;

        public void Configure(SpriteRenderer target, bool facesRight)
        {
            sprite = target;
            artFacesRight = facesRight;
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            var vx = _body.velocity.x;
            if (sprite == null || Mathf.Abs(vx) < threshold) return;
            var movingRight = vx > 0f;
            sprite.flipX = movingRight != artFacesRight;
        }
    }
}
