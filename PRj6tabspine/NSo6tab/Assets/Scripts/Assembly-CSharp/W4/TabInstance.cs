namespace W4
{
    public class TabInstance : ITabInstance
    {
        public void Start()
        {
            new GameMidlet();
            TileMap.loadTileMapArr();
            SplashScr.gI().switchToMe();
        }
        
        public void Update()
        {
            Session_ME.update();
        }
        
        public void FixedUpdate()
        {
            ipKeyboard.update();
            GameCanvas.gI().update();
            RMS.update();
            DataInputStream.update();
            SMS.update();
            Net.update();
            Functions.Auto.Handle.Fixed();
        }
        
        public void Paint(mGraphics g)
        {
            GameCanvas.gI().paint(g);
        }
        
        public void KeyPressed(int keyCode)
        {
            GameCanvas.gI().keyPressed(keyCode);
        }
        
        public void KeyReleased(int keyCode)
        {
            GameCanvas.gI().keyReleased(keyCode);
        }
        
        public void PointerPressed(int x, int y)
        {
            if (MotherCanvas.instance != null)
                MotherCanvas.instance.pointerPressed(x, y);
            else
                GameCanvas.gI().pointerPressed(x, y);
        }
        
        public void PointerDragged(int x, int y)
        {
            if (MotherCanvas.instance != null)
                MotherCanvas.instance.pointerDragged(x, y);
            else
                GameCanvas.gI().pointerDragged(x, y);
        }
        
        public void PointerReleased(int x, int y)
        {
            if (MotherCanvas.instance != null)
                MotherCanvas.instance.pointerReleased(x, y);
            else
                GameCanvas.gI().pointerReleased(x, y);
        }
        
        public string GetStatus()
        {
            if (Session_ME.connecting)
                return "Đang kết nối...";
            if (!Session_ME.connected)
                return "Chưa kết nối";
            if (Char.getMyChar() != null && !string.IsNullOrEmpty(Char.getMyChar().cName))
                return "Online: " + Char.getMyChar().cName;
            return "Đã kết nối";
        }
    }
}