public interface ITabInstance
{
    void Start();
    void Update();
    void FixedUpdate();
    void Paint(mGraphics g);
    void KeyPressed(int keyCode);
    void KeyReleased(int keyCode);
    void PointerPressed(int x, int y);
    void PointerDragged(int x, int y);
    void PointerReleased(int x, int y);
    string GetStatus();
}
