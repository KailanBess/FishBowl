using System;using System.Drawing;using System.Reflection;using System.Windows.Forms;using EmulatorHub;
class PlayFitTests
{
    static int checks;
    static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
    static Rectangle Fit(Rectangle area,Size content,Padding crop,int chrome,bool keep)
    { return (Rectangle)typeof(PlayWindowHost).GetMethod("FitViewport",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{area,content,crop,chrome,keep}); }
    static int Main(){try{
        foreach(var viewport in new[]{new Rectangle(0,0,1280,720),new Rectangle(100,50,1920,1080),new Rectangle(0,0,800,1200)})
        foreach(var content in new[]{new Size(256,384),new Size(512,192),new Size(384,256)})
        foreach(int chrome in new[]{0,24,48}){
            var fitted=Fit(viewport,content,Padding.Empty,chrome,true);
            Check(viewport.Contains(fitted),"vertical, horizontal and rotated layouts fit inside windowed/fullscreen viewport");
            Check(Math.Abs((double)fitted.Width/(fitted.Height-chrome)-(double)content.Width/content.Height)<0.015,"game proportions exclude visible native menu rows");
        }
        var area=new Rectangle(0,0,1200,700);
        Check(Fit(area,new Size(256,384),Padding.Empty,24,false)==area,"other emulators retain existing fill behavior unless enabled");
        Check(Fit(area,Size.Empty,Padding.Empty,0,true)==area,"unavailable original client size falls back safely");
        var cropFit=Fit(area,new Size(276,434),new Padding(10,30,10,20),0,true);
        Check(Math.Abs((double)cropFit.Width/cropFit.Height-256d/384)<0.01,"custom toolbar and status crops are excluded from screen proportions");
        var settings=Json.Deserialize<PlayViewSettings>(Json.Serialize(new PlayViewSettings{KeepAspectRatio=true,ShowControls=true}));
        Check(settings.KeepAspectRatio==true&&settings.ShowControls,"optional fit preference survives saved record roundtrip");
        Check(Json.Deserialize<PlayViewSettings>("{}").KeepAspectRatio==null,"older profiles retain automatic platform fitting");
        Console.WriteLine("PASS: "+checks+" Play screen fitting and compatibility checks.");return 0;
    }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
}
