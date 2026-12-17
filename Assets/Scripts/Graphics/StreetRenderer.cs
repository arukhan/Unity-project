using UnityEngine;
public partial class PatrolGame
{
    Texture2D cityBackground;
    GUIStyle streetDoorStyle;
    readonly System.Collections.Generic.Dictionary<string,Texture2D> streetTextures = new System.Collections.Generic.Dictionary<string,Texture2D>();
    void DrawStreet(Rect map)
    {
        if(cityBackground==null)
        {
            cityBackground=Resources.Load<Texture2D>("DeadDropStreet/background");
            if(cityBackground!=null) cityBackground.filterMode=FilterMode.Point;
        }
        if(cityBackground!=null) GUI.DrawTexture(World(0,0,16,10,map),cityBackground,ScaleMode.StretchToFill);
        else RectFill(map,new Color(.17f,.19f,.19f));
        // Draw all individual transparent sprites above the road background.
        foreach(var item in StreetAssetLayout.Items)
        {
            Texture2D sprite;
            if(!streetTextures.TryGetValue(item.name,out sprite))
            {
                sprite=Resources.Load<Texture2D>("DeadDropStreet/"+item.name);
                if(sprite!=null) sprite.filterMode=FilterMode.Point;
                streetTextures[item.name]=sprite;
            }
            if(sprite!=null) GUI.DrawTexture(World(item.visual.x,item.visual.y,item.visual.width,item.visual.height,map),sprite,ScaleMode.StretchToFill,true);
        }
        if(streetDoorStyle==null)
        {
            streetDoorStyle=new GUIStyle(small);
            streetDoorStyle.fontSize=12;
            streetDoorStyle.fontStyle=FontStyle.Bold;
            streetDoorStyle.alignment=TextAnchor.MiddleCenter;
        }
        if(completedMask==7)
        {
            Rect zone=World(extractionPoint.x-.65f,extractionPoint.y-.48f,1.3f,.96f,map);
            RectFill(zone,new Color(.12f,.58f,.37f,.55f));
            Rect inner=World(extractionPoint.x-.53f,extractionPoint.y-.36f,1.06f,.72f,map);
            RectFill(inner,new Color(.10f,.22f,.18f,.85f));
            streetDoorStyle.normal.textColor=new Color(.65f,1f,.77f);
            GUI.Label(inner,"SAFE ZONE\n[E] EVACUATE",streetDoorStyle);
        }
        DrawStreetEntrance(map,0,2.73f,7.30f,"HOSPITAL");
        DrawStreetEntrance(map,1,13.12f,7.10f,"POLICE");
        DrawStreetEntrance(map,2,11.36f,2.12f,"STORE");
        Text(new Rect(map.x+15,map.y+3,map.width-30,24),"DEAD DROP / ABANDONED CITY",small);
    }
    void DrawStreetEntrance(Rect map,int i,float x,float y,string name)
    {
        bool done=(completedMask&(1<<i))!=0;
        bool open=i==0 || (completedMask&(1<<(i-1)))!=0;
        Color accent=done?new Color(.38f,.86f,.62f):open?new Color(1f,.83f,.40f):new Color(.76f,.44f,.43f);
        Rect plate=World(x-.58f,y+.02f,1.16f,.32f,map);
        RectFill(plate,new Color(.05f,.09f,.10f,.88f));
        streetDoorStyle.normal.textColor=accent;
        GUI.Label(plate,done?"DONE":open?"E  ENTER":"LOCKED",streetDoorStyle);
    }
}
