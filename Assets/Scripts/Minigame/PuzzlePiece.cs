using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Satu potongan foto yang bisa digeser (drag). Posisi benarnya = anak prefab bernama "Slot_" + Piece Name.
    /// Image di objek ini = gambar potongan (ganti Source Image di Inspector).
    /// </summary>
    public class PuzzlePiece : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public string pieceName = "Potongan";

        public bool Locked { get; private set; }

        PuzzleGame game;
        Image image;
        Vector3 grabOffset;
        bool dragging;

        public void Setup(PuzzleGame owner)
        {
            game = owner;
            Locked = false;
            image = GetComponent<Image>();
            if (image != null)
            {
                image.raycastTarget = true;
                // Area sentuh mengikuti bentuk sobekan (bagian transparan tidak menghalangi potongan lain).
                // Hanya aktif kalau tekstur potongan "Read/Write Enabled".
                if (image.sprite != null && image.sprite.texture != null && image.sprite.texture.isReadable)
                    image.alphaHitTestMinimumThreshold = 0.1f;
            }
            Shadow sh = GetComponent<Shadow>();
            if (sh != null) sh.enabled = true;
        }

        public void Lock()
        {
            Locked = true;
            dragging = false;
            if (image != null) image.raycastTarget = false;
            Shadow sh = GetComponent<Shadow>();
            if (sh != null) sh.enabled = false;   // setelah menempel, bayangan dimatikan supaya foto tampak utuh
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (Locked || game == null || !game.CanDrag) return;
            transform.SetAsLastSibling();
            grabOffset = transform.position - (Vector3)eventData.position;
            dragging = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!dragging) return;
            transform.position = (Vector3)eventData.position + grabOffset;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!dragging) return;
            dragging = false;
            game.OnPieceReleased(this);
        }

        public IEnumerator MoveRoutine(Vector3 toPos, float seconds)
        {
            Vector3 fromPos = transform.position;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / seconds));
                transform.position = Vector3.Lerp(fromPos, toPos, k);
                yield return null;
            }
            transform.position = toPos;
        }
    }
}
