using Lunina.Player;
using Lunina.Vfx;
using Lunina.Audio;
using UnityEngine;

namespace Lunina.Missions
{
    public sealed class TrashBin : MonoBehaviour, IInteractable
    {
        private PlayerTopDownController _inside;
        private float _blockedUntil;
        public string Prompt => _inside == null ? "Спрятаться в баке" : "Вылезти";
        public bool CanInteract(Interactor user) => _inside != null ||
            (Time.time >= _blockedUntil && user.GetComponent<PlayerTopDownController>().CanEnterBin);

        public void Eject()
        {
            if (_inside == null) return;
            _blockedUntil = Time.time + 2f;
            _inside.SetHidden(false);
            _inside = null;
            GetComponent<SpriteRenderer>().sprite = PixelArt.Bin(false);
        }

        private void Start() => GetComponent<SpriteRenderer>().sprite = PixelArt.Bin(false);

        public void Interact(Interactor user)
        {
            if (!CanInteract(user)) return;
            var player = user.GetComponent<PlayerTopDownController>();
            bool entering = _inside == null;
            if (entering && gameObject.scene.name != Lunina.Core.SceneNames.Courtyards) player.GetComponent<Rigidbody2D>().position = transform.position;
            _inside = entering ? player : null;
            player.SetHidden(entering);
            GetComponent<SpriteRenderer>().sprite = PixelArt.Bin(entering);
            AudioService.PlayCue(entering ? Sfx.UiClose : Sfx.UiOpen);
            if (entering) VfxService.Popup("Хорошо, что сегодня бумага.", transform.position, Color.white);
        }
    }
}
