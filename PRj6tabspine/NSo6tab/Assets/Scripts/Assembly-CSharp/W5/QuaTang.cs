using System;
namespace W5 {
public static class QuaTang {
 public class GiftOption { public int id; public int param; }
 public class GiftItem { public short id; public int quantity; public bool locked; public GiftOption[] options; }
 public class Gift { public string code; public long expires; public bool claimed; public int remaining; public GiftItem[] items; }
 static Gift[] gifts=Array.Empty<Gift>(); static int selected=-1; static int selectedItem=-1; static readonly Scroll scroll=new Scroll();
 public static void request(){ Service.gI().requestGiftCatalog(); }
 public static void onMessage(Message m){int n=m.reader().readUnsignedByte(); gifts=new Gift[n]; for(int i=0;i<n;i++){var g=new Gift();g.code=m.reader().readUTF();g.expires=m.reader().readLong();g.claimed=m.reader().readBoolean();g.remaining=m.reader().readInt();int c=m.reader().readUnsignedByte();g.items=new GiftItem[c];for(int j=0;j<c;j++){GiftItem item=new GiftItem();item.id=m.reader().readShort();item.quantity=m.reader().readInt();item.locked=m.reader().readBoolean();int optionCount=m.reader().readUnsignedByte();item.options=new GiftOption[optionCount];for(int k=0;k<optionCount;k++){GiftOption option=new GiftOption();option.id=m.reader().readUnsignedByte();option.param=m.reader().readInt();item.options[k]=option;}g.items[j]=item;}gifts[i]=g;} selected=n>0?0:-1; selectedItem=-1; updateCommand();}
 public static void paint(mGraphics g)
 {
  int x=GameScr.popupX+8,y=GameScr.popupY+28,w=GameScr.popupW-16,h=GameScr.popupH-36;
  const int rowH=72;
  g.setColor(3355446);g.drawRect(x,y,w,h);
  scroll.setStyle(gifts.Length,rowH,x,y,w,h,true,1);
  scroll.setClip(g,x,y,w,h);
  for(int i=0;i<gifts.Length;i++)
  {
   Gift a=gifts[i];int yy=y+i*rowH;
   g.setColor(0);g.fillRect(x+3,yy+3,w-6,66);
   g.setColor(i==selected?16777215:6710886);g.drawRect(x+3,yy+3,w-6,66);
   string state=a.claimed?"Đã nhận":(a.expires<=0?"Không giới hạn":("Hết hạn: "+new DateTime(1970,1,1).AddMilliseconds(a.expires).ToLocalTime().ToString("HH:mm dd/MM/yyyy")));
   int textX=x+8,textY=yy+8;
   string prefix="Mã Quà Tặng: ";
   mFont.tahoma_7_white.drawString(g,prefix,textX,textY,0);
   int codeX=textX+mFont.tahoma_7_white.getWidth(prefix);
   mFont.tahoma_7b_yellow.drawString(g,a.code,codeX,textY,0);
   (a.claimed?mFont.tahoma_7_yellow:mFont.tahoma_7_white).drawString(g," - "+state,codeX+mFont.tahoma_7b_yellow.getWidth(a.code),textY,0);
   mFont.tahoma_7_white.drawString(g,"Còn: "+a.remaining+" lượt nhận",x+w-10,textY,mFont.RIGHT);
   int boxSize=32,boxY=yy+29,maxItems=(w-16)/boxSize;
   for(int j=0;j<a.items.Length&&j<maxItems;j++)
   {
    int boxX=x+8+j*boxSize;
    g.setColor(1381656);g.fillRect(boxX,boxY,boxSize,boxSize);
    g.setColor(i==selected&&j==selectedItem?16777215:6710886);g.drawRect(boxX,boxY,boxSize,boxSize);
    SmallImage.drawSmallImage(g,ItemTemplates.getIcon(a.items[j].id),boxX+boxSize/2,boxY+boxSize/2,0,mGraphics.HCENTER|mGraphics.VCENTER);
   }
  }
  GameScr.resetTranslate(g);
 }
 public static void updateKey()
 {
  int x=GameScr.popupX+8,y=GameScr.popupY+28,w=GameScr.popupW-16,h=GameScr.popupH-36;
  scroll.setStyle(gifts.Length,72,x,y,w,h,true,1);
  ScrollResult r=scroll.updateKey();
  if(GameCanvas.isTouch&&r.isFinish&&r.selected>=0&&r.selected<gifts.Length)
  {
   if(selected!=r.selected)selectedItem=-1;
   selected=r.selected;updateCommand();
   int boxSize=32;
   int localX=GameCanvas.px-(x+8);
   int itemIndex=localX/boxSize;
   int itemY=y+selected*72-scroll.cmy+29;
   int maxItems=(w-16)/boxSize;
   if(localX>=0&&itemIndex>=0&&itemIndex<gifts[selected].items.Length&&itemIndex<maxItems&&GameCanvas.py>=itemY&&GameCanvas.py<=itemY+boxSize)
   {
    selectedItem=itemIndex;
    openItemInfo(gifts[selected].items[itemIndex]);
   }
  }
  scroll.updatecm();GameCanvas.clearKeyHold();GameCanvas.clearKeyPressed();
 }
 static void openItemInfo(GiftItem giftItem)
 {
  if(giftItem==null)return;
  ItemTemplate template=ItemTemplates.get(giftItem.id);
  if(template==null)return;
  Item item=new Item();
  item.template=template;
  item.quantity=giftItem.quantity;
  item.isLock=giftItem.locked;
  item.expires=-1L;
  item.options=new MyVector();
  if(giftItem.options!=null)for(int i=0;i<giftItem.options.Length;i++)item.options.addElement(new ItemOption(giftItem.options[i].id,giftItem.options[i].param));
  item.typeUI=Item.UI_SHOP_ONLINE;
  GameScr.gI().updateItemInfo(item.typeUI,item);
 }
 static void updateCommand(){if(selected>=0&&!gifts[selected].claimed)GameScr.gI().left=new Command("Nhận quà",99988);else GameScr.gI().left=null;}
 public static void claim(){if(selected>=0&&!gifts[selected].claimed)Service.gI().claimGift(gifts[selected].code);}
}
}