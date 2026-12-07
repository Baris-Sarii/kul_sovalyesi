    using UnityEngine;

    public class PlayerMoveController : MonoBehaviour
    {
        public Rigidbody2D karekterRigidbody;
        public float karekterinHizi;
        public Transform modelObjesi;
        public bool zeminde = true , zipla = false;
        public Vector2 karekterGuncelHiz;
        public float zimplamaKuvveti;
    
    
    
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            karekterRigidbody = GetComponent<Rigidbody2D>();
        
        }

        // Update is called once per frame
        void Update()
        {
            InputAlici();
            //YercekimiUygula() ;
            karekterGuncelHiz = karekterRigidbody.linearVelocity;
        }   


        void InputAlici()
        {
            if(!PlayerManager.instance.playerHealtController.alive) return; 

            if (Input.GetKey(KeyCode.RightArrow))
            {
                KarekteriHareketEttir(1);
            }
            else if(Input.GetKey(KeyCode.LeftArrow))
            {
                KarekteriHareketEttir(-1);
            }
            else
            {
                karekterRigidbody.linearVelocity = new Vector2(0f, karekterRigidbody.linearVelocityY);
                PlayerManager.instance.playerAnimationController.PlayIdleAnimation();
            }

            if (Input.GetKeyDown(KeyCode.UpArrow))
            {
                Zipla();
            }
        }
    
      
        void KarekteriHareketEttir(float hareketYonu)
        {
            PlayerManager.instance.playerAnimationController.PlayWalkAnimation();
            FlipKarekter(hareketYonu);
            Vector2 yeniHiz = new Vector2(hareketYonu * karekterinHizi, karekterRigidbody.linearVelocityY);    
            karekterRigidbody.linearVelocity = yeniHiz;


            //Vector2 adimBuyuklugu = new Vector2(1, 0) * karekterinHizi * Time.deltaTime * hareketYonu;        
            //Vector2 hareketEdilecekPozisyon = new Vector2(transform.position.x, transform.position.y) + adimBuyuklugu;
            //karekterRigidbody.MovePosition(hareketEdilecekPozisyon);
        }

        void FlipKarekter(float hareketYonu)
        {
            if (hareketYonu > 0) modelObjesi.localScale = new Vector3(-1, 1, 1);
            else if (hareketYonu < 0) modelObjesi.localScale = new Vector3(1, 1, 1);

        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (collision.gameObject.CompareTag("Platform") || collision.transform.root.CompareTag("Platform"))
            {
                zeminde = true;
                zipla = false;  
            }
            
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            if(collision.gameObject.CompareTag("Platform") || collision.transform.root.CompareTag("Platform"))
            {
                zeminde = false;
            }
        }
        private void OnTriggerStay2D(Collider2D collision)
        {
            if (collision.CompareTag("Platform") || collision.transform.root.CompareTag("Platform")) { zeminde = true; zipla=false; }
        
        }

        private void OnTriggerExit2D(Collider2D collision)
        {
            if (collision.CompareTag("Platform")) { zeminde = false; }
        }


        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag("Platform")) 
            {
                zeminde = true;
                zipla = false;
            } 
        }

        void Zipla()
        {
            if (zeminde && !zipla)
            {
                zipla = true;
                zeminde =  false;
                karekterRigidbody.linearVelocity = new Vector2(karekterRigidbody.linearVelocity.x, 0f);
                Vector2 ziplamaKuv = new Vector2(0f, zimplamaKuvveti);
                karekterRigidbody.AddForce(ziplamaKuv, ForceMode2D.Impulse);
            }
        
            
        }












    }




