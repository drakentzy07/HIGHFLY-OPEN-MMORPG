using Insthync.CameraAndInput;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MultiplayerARPG.Demo
{
    // Android-only overlay; original gameplay controller and game data stay intact.
    public sealed class HighflyMobileHud : MonoBehaviour
    {
        private RectTransform safe;
        private CanvasGroup group;
        private static Sprite circle;
        private static Font font;
        private Rect lastSafe;
        private Vector2Int lastScreen;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Application.isMobilePlatform) return;
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
            OnScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }
        private static void OnScene(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "DemoMap" && scene.name != "DemoDungeon") return;
            if (FindFirstObjectByType<HighflyMobileHud>() != null) return;
            var root = new GameObject("HIGHFLY Mobile Controls", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(root, scene);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 8;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1;
            root.AddComponent<HighflyMobileHud>().Build();
        }
        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            var r = obj.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }
        private static Sprite Circle()
        {
            if (circle != null) return circle;
            var tex = new Texture2D(128,128,TextureFormat.RGBA32,false);
            var pixels = new Color32[128*128];
            for(int y=0;y<128;y++) for(int x=0;x<128;x++)
            {
                float d = Vector2.Distance(new Vector2(x,y),new Vector2(63.5f,63.5f));
                byte alpha=(byte)Mathf.RoundToInt(255*Mathf.Clamp01(63.5f-d));
                pixels[y*128+x]=new Color32(255,255,255,alpha);
            }
            tex.SetPixels32(pixels); tex.Apply(false,true);
            circle=Sprite.Create(tex,new Rect(0,0,128,128),new Vector2(.5f,.5f));
            return circle;
        }
        private static Image Disk(RectTransform r, Color color, bool raycast)
        {
            var img=r.gameObject.AddComponent<Image>();
            img.sprite=Circle(); img.color=color; img.raycastTarget=raycast;
            return img;
        }
        private static void Label(RectTransform parent,string label,int size)
        {
            if(font==null) font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var r=Rect("Label",parent,new Vector2(.5f,.5f),Vector2.zero,Vector2.zero);
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;
            var t=r.gameObject.AddComponent<Text>();t.font=font;t.text=label;t.fontSize=size;t.alignment=TextAnchor.MiddleCenter;t.color=Color.white;t.raycastTarget=false;
        }
        private void Build()
        {
            safe=Rect("Safe area",transform,new Vector2(.5f,.5f),Vector2.zero,Vector2.zero);
            group=safe.gameObject.AddComponent<CanvasGroup>();
            ApplySafe();
            // Camera swipe zone only on the right side, above the action buttons.
            var look=Rect("Camera swipe",safe,new Vector2(1,.5f),new Vector2(-182,42),new Vector2(350,220));
            look.gameObject.AddComponent<Image>().color=new Color(1,1,1,0.001f);
            var swipe=look.gameObject.AddComponent<MobileSwipeArea>();
            swipe.axisXName="Mouse X"; swipe.axisYName="Mouse Y";
            swipe.xSensitivity=.25f; swipe.ySensitivity=.25f;
            look.gameObject.AddComponent<HighflyTouchButton>().keyName="CameraRotate";
            var pad=Rect("Movement joystick",safe,Vector2.zero,new Vector2(118,118),new Vector2(176,176));
            Disk(pad,new Color(.06f,.10f,.17f,.60f),true);
            var rim=Rect("Rim",pad,new Vector2(.5f,.5f),Vector2.zero,new Vector2(153,153));
            Disk(rim,new Color(.30f,.62f,.85f,.22f),false);
            var knob=Rect("Knob",pad,new Vector2(.5f,.5f),Vector2.zero,new Vector2(70,70));
            Disk(knob,new Color(.55f,.83f,1f,.8f),false);
            pad.gameObject.AddComponent<HighflyTouchStick>().knob=knob;
            // Keep the original clickable skill hotbar in the middle of the screen.
            AddButton("ATK","Attack",new Vector2(-84,92),92,new Color(.63f,.20f,.16f,.9f));
            AddButton("USAR","Activate",new Vector2(-205,108),78,new Color(.20f,.43f,.63f,.88f));
            AddButton("SALTO","Jump",new Vector2(-84,202),72,new Color(.16f,.31f,.52f,.9f));
            AddButton("DASH","Dash",new Vector2(-177,209),70,new Color(.16f,.31f,.52f,.9f));
            AddButton("OBJ.","FindEnemy",new Vector2(-275,207),68,new Color(.20f,.43f,.63f,.88f));
            AddButton("BOTIN","PickUpItem",new Vector2(-295,109),68,new Color(.20f,.43f,.63f,.88f));
            var sprint=Rect("Sprint",safe,Vector2.zero,new Vector2(244,87),new Vector2(68,68));
            Disk(sprint,new Color(.16f,.31f,.52f,.9f),true);Label(sprint,"CORRER",13);
            sprint.gameObject.AddComponent<HighflyTouchButton>().keyName="Sprint";
        }
        private void AddButton(string label,string key,Vector2 pos,float size,Color color)
        {
            var r=Rect(label,safe,new Vector2(1,0),pos,new Vector2(size,size));
            Disk(r,color,true);Label(r,label,label.Length>4?15:19);
            r.gameObject.AddComponent<HighflyTouchButton>().keyName=key;
        }
        private void ApplySafe()
        {
            if(Screen.width==0 || Screen.height==0)return;
            var a=Screen.safeArea;
            safe.anchorMin=new Vector2(a.xMin/Screen.width,a.yMin/Screen.height);
            safe.anchorMax=new Vector2(a.xMax/Screen.width,a.yMax/Screen.height);
            safe.offsetMin=safe.offsetMax=Vector2.zero;
            lastSafe=a;lastScreen=new Vector2Int(Screen.width,Screen.height);
        }
        private void Update()
        {
            if(safe==null)return;
            if(lastSafe!=Screen.safeArea || lastScreen!=new Vector2Int(Screen.width,Screen.height))ApplySafe();
            bool blocked=UIBlockController.IsBlockController();
            if(group.blocksRaycasts==blocked)
            {
                group.blocksRaycasts=!blocked;group.alpha=blocked?0:1;
                if(blocked)ResetInputs();
            }
        }
        private void OnApplicationPause(bool paused){if(paused)ResetInputs();}
        private void OnDisable(){ResetInputs();}
        private void ResetInputs()
        {
            foreach(var b in GetComponentsInChildren<HighflyTouchButton>(true))b.Release();
            foreach(var s in GetComponentsInChildren<HighflyTouchStick>(true))s.Release();
            InputManager.SetAxis("Mouse X",0);InputManager.SetAxis("Mouse Y",0);
        }
    }
    public sealed class HighflyTouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public string keyName;
        private int? pointer;
        public void OnPointerDown(PointerEventData e)
        {
            if(pointer.HasValue || string.IsNullOrEmpty(keyName))return;
            pointer=e.pointerId;InputManager.SetButtonDown(keyName);
        }
        public void OnPointerUp(PointerEventData e){if(pointer==e.pointerId)Release();}
        public void Release(){if(pointer.HasValue){pointer=null;InputManager.SetButtonUp(keyName);}}
        private void OnDisable(){Release();}
    }
    public sealed class HighflyTouchStick : MonoBehaviour,IPointerDownHandler,IDragHandler,IPointerUpHandler
    {
        public RectTransform knob;
        private int? pointer;
        public void OnPointerDown(PointerEventData e){if(pointer.HasValue)return;pointer=e.pointerId;OnDrag(e);}
        public void OnDrag(PointerEventData e)
        {
            if(pointer!=e.pointerId)return;
            var r=(RectTransform)transform;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(r,e.position,e.pressEventCamera,out Vector2 p))return;
            var v=Vector2.ClampMagnitude(p/60f,1f);
            if(v.magnitude<.12f)v=Vector2.zero;
            knob.anchoredPosition=v*60f;
            InputManager.SetAxis("Horizontal",v.x);InputManager.SetAxis("Vertical",v.y);
            InputManager.UpdateMobileInputDragging();
        }
        public void OnPointerUp(PointerEventData e){if(pointer==e.pointerId)Release();}
        public void Release(){pointer=null;if(knob!=null)knob.anchoredPosition=Vector2.zero;InputManager.SetAxis("Horizontal",0);InputManager.SetAxis("Vertical",0);}
        private void OnDisable(){Release();}
    }
}
