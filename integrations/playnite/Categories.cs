using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

public sealed partial class LumaCollections {
    // Keep display preferences outside the database. Names, sorting and the
    // currently selected preset stay intact on every switch.
    const string CategoryKey = "LumaCategoryMode";
    internal static class CategoryPreference {
        public const string Text = "Nombres", Icons = "Iconos";
        public static string Load(string path){
            try {
                var f=new FileInfo(path);
                if(f.Exists && f.Length<=24 && File.ReadAllText(path).Trim()==Icons)return Icons;
            }catch(IOException){}catch(UnauthorizedAccessException){}
            return Text;
        }
        public static bool Save(string path,string value){
            if(value!=Text && value!=Icons)return false;
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                try {
                    File.WriteAllText(temp,value);
                    if(File.Exists(path))File.Replace(temp,path,null);
                    else File.Move(temp,path);
                }finally{if(File.Exists(temp))File.Delete(temp);}
                return true;
            }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
        }
    }
    string categoryMode=CategoryPreference.Text;
    string categoryFile;
    int? categoryInputTick;
    private void StartCategories(){
        if(!artActive || Application.Current==null)return;
        categoryFile=Path.Combine(GetPluginUserDataPath(),"categories.txt");
        categoryMode=CategoryPreference.Load(categoryFile);
        Application.Current.Resources[CategoryKey]=categoryMode;
        EventManager.RegisterClassHandler(typeof(Window),Keyboard.PreviewKeyDownEvent,
            new KeyEventHandler(CategoryKeyDown),true);
        EventManager.RegisterClassHandler(typeof(Window),Keyboard.KeyDownEvent,
            new KeyEventHandler(CategoryKeyDown),true);
    }
    private void CategoryKeyDown(object sender,KeyEventArgs e){
        if(!running || !artActive || center!=null || e.Handled || Keyboard.Modifiers!=ModifierKeys.None)return;
        if(e.Key!=System.Windows.Input.Key.Y && Pad(e)!="Y")return;
        var window=sender as Window;
        if(window==null || !window.IsActive)return;
        var button=FindElement(window,"LumaCategorySwitch") as ButtonBase;
        if(button==null || !button.IsVisible || !button.IsEnabled)return;
        e.Handled=true;
        int now=Environment.TickCount;
        if(e.IsRepeat || (categoryInputTick.HasValue && unchecked((uint)(now-categoryInputTick.Value))<230))return;
        categoryInputTick=now;
        ToggleCategory();
    }
    private bool ToggleCategory(){
        if(!running || !artActive || Application.Current==null || String.IsNullOrEmpty(categoryFile))return false;
        string next=categoryMode==CategoryPreference.Icons?CategoryPreference.Text:CategoryPreference.Icons;
        if(!CategoryPreference.Save(categoryFile,next)){
            if(logger!=null)logger.Warn("Luma · No se pudo guardar el estilo de categorías");
            return false;
        }
        categoryMode=next;
        Application.Current.Resources[CategoryKey]=next;
        return true;
    }
}
