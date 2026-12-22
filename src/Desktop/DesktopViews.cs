using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Web.Script.Serialization;

partial class Luz
{
    int desktopTab, libraryPage, filterIndex, metricsPage, historyPage;
    readonly string[] libraryFilters =
    {
        "Todos",
        "Favoritos",
        "Instalados",
        "Recientes",
        "Plataformas",
        "Aplicaciones"
    };
    readonly List<double[]> curves = new List<double[]>();
    Dictionary<string, object> snapshot = new Dictionary<string, object>();
    string lastSampleText = "", mobileKey = "";
    int favRevision = -1;
    List<string> favOrder = new List<string>();
    static string Fit42(string s, int length)
    {
        return s.Length > length ? s.Substring(0, length - 1) + "…" : s;
    }

    TextBox findGame;
    void StartSearch42()
    {
        if (findGame == null)
        {
            findGame = new TextBox
            {
                BackColor = card,
                ForeColor = white,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 15, FontStyle.Regular, GraphicsUnit.Pixel),
                MaxLength = 80,
                AccessibleName = "Buscar juego",
                Visible = false
            };
            findGame.SetBounds(388, 86, 265, 25);
            findGame.TextChanged += delegate
            {
                libraryPage = 0;
                Render();
            };
            Controls.Add(findGame);
        }

        findGame.Visible = true;
        findGame.Focus();
        findGame.SelectAll();
        Render();
    }

    void EndSearch42()
    {
        if (findGame == null)
            return;
        findGame.Text = "";
        findGame.Hide();
        ActiveControl = null;
        Render();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (desktopTab == 3)
        {
            libraryPage = Math.Max(0, libraryPage + (e.Delta < 0 ? 1 : -1));
            Render();
        }

        base.OnMouseWheel(e);
    }

    void Tab42(int tab)
    {
        if (tab == 2)
        {
            EditDeck();
            return;
        }

        EndSearch42();
        preflight152=-1;
        modules110=energy110=setup80=maintenanceOpen80=healthOpen80=false;
        desktopTab = tab;
        Enter56();
        focus = -1;
        zone = identify = dragY = -1;
        wake.Set();
        if (tab == 3)
        {
            try
            {
                LoadLibrary();
            }
            catch
            {
                MessageBox.Show("No se pudo completar la lectura de la biblioteca.");
            }

            libraryPage = filterIndex = 0;
            favRevision = -1;
        }

        Update42();
        Render();
    }

    long stamp60=-1;bool stale60;
    internal static bool Old60(long sample,long now){return sample>0&&(now-sample>=7500||now<sample-2000);}
    void Update42()
    {
        if(healthOpen80&&(DateTime.UtcNow-sampled80).TotalSeconds>=3)Render();
        var received=report;
        if (lastSampleText != received)
        {
            lastSampleText = received;
            snapshot = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(lastSampleText);
            long stamp=(long)Read42("sampleUtc");
            if(stamp>0&&stamp==stamp60)return;
            if(Old60(stamp60,stamp)){curves.Clear();history57.Clear();}
            stamp60=stamp;stale60=Old60(stamp,Utc60());
            Trends57();
            var points = new[]
            {
                Read42("cpu"),
                Read42("gpu")
            };
            if (points.Any(x => x >= 0))
            {
                curves.Add(points);
                if (curves.Count > 30)
                    curves.RemoveAt(0);
            }

            if (desktopTab == 1)
                Render();
        }

        bool paused=Old60(stamp60,Utc60());
        if(paused!=stale60){stale60=paused;if(desktopTab==1)Render();}
        if (desktopTab == 3)
        {
            RefreshLibrary80();
            var d = hub == null ? null : hub.Devices.FirstOrDefault();
            string id = d == null ? "" : d.Id;
            int revision = d == null ? (int)System.IO.File.GetLastWriteTimeUtc(Local60).Ticks : d.Grid == null ? 0 : d.Grid.revision;
            if (id != mobileKey || revision != favRevision)
            {
                mobileKey = id;
                favRevision = revision;
                HubServer.Layout layout=null;try{layout=d==null?LocalDeck60(Local60):hub.ReadLayout(id);}catch{}
                favOrder = layout == null ? new List<string>() : layout.favorites;
                Render();
            }
        }
    }

    double Read42(string name)
    {
        object value;
        return snapshot.TryGetValue(name, out value) && value != null ? Convert.ToDouble(value) : -1;
    }

    string Value42(string name, string unit = "")
    {
        object value;
        return snapshot.TryGetValue(name, out value) && value != null ? value.ToString() + unit : "—";
    }

    // The spine stays in place under every embedded view. A hidden module
    // does not leave a dead button or move the menu/back targets.
    void Header42()
    {
        string[] labels={"Inicio","Juegos","Deck","Luces","Audio","Mando","Menú"};
        int[] pages={129,3,2,0,113,9,MenuTab115};
        int[] glyphs={0xe80f,0xe8f1,0xe80a,0xe793,0xe767,0xe7fc,0xe700};
        int[] widths={78,87,72,78,77,83,84};
        int x=129;
        for(int i=0;i<pages.Length;i++){
            int id=pages[i],w=widths[i];
            if(id==9&&!edition110.Has("controllers")||id==0&&!edition110.Has("lighting"))continue;
            bool menu=id==MenuTab115;
            if(menu)x=630;
            bool hot=Hit(x,11,w,40,()=>{
                if(id==MenuTab115){if(Current57==MenuTab115)Back57();else Explore115();}
                else if(id==129)HomeScreen129();
                else if(id==113)OpenAudio113();
                else if(id==9)OpenPad61();
                else Navigate57(id);
            });
            bool active=Current57==id;
            var tone=menu?lav:mint;
            if(active||hot||menu){
                Studio117.Plate(g,new Rectangle(x,11,w,40),Studio117.Tint(bg,tone,active?24:hot?14:9),
                    Studio117.Tint(bg,tone,active?12:6),A(active?120:hot?89:56,tone),11);
            }
            Ico(glyphs[i],x+15,31,15,active?tone:hot?white:menu?lav:muted);
            Studio117.Text(g,labels[i],new Rectangle(x+25,12,w-30,38),14,active||hot?white:menu?lav:C(0xd6d9e9),true,true);
            if(active)Box(x+w/2-13,55,26,3,1,tone);
            x+=w+4;
        }
        if(Front57!=null){
            bool hot=Hit(722,11,86,40,()=>Back57());
            Ico(0xe72b,738,31,15,hot?mint:lav);
            Studio117.Text(g,"Volver",new Rectangle(750,11,54,40),14,hot?white:muted,true,true);
        }else if(desktopTab==0){
            Switch(748,19,enabled,()=>{enabled=!enabled;Save();});
        }
    }

    void Footer42()
    {
        Line(25, 560, 894, 560, stroke);
        if (desktopTab == 0)
        {
            Dot(36, 592, 4, hub != null ? mint : muted);
            Txt(hub == null ? "Móvil inactivo" : hub.Devices.Length + (hub.Devices.Length == 1 ? " vinculado" : " vinculados"), 51, 592, 14, muted);
            StudioBar();
        }
        else
        {
            Dot(35, 591, 4, hub == null ? muted : mint);
            Txt(hub == null ? "Acceso móvil desactivado" : "Acceso móvil activo", 50, 591, 14, muted);
            if(desktopTab!=4)Chip("Panel rápido", 422, 574, 147, OpenPanel, false, 0xe80a);
            if(edition110.Has("mobile"))Chip("Conectar móvil", 735, 574, 158, ShowHub, false, 0xe8ea);
        }
    }

    void Gauge42(int x, int y, string name, string value, double portion, Color tone)
    {
        Surface53(x,y,207,105,tone,false);
        if(portion>=0){
            using(var pen=new Pen(A(43,tone),4))g.DrawArc(pen,x+153,y+16,35,35,135,270);
            if(portion>0)using(var pen=new Pen(tone,4))g.DrawArc(pen,x+153,y+16,35,35,135,(float)Math.Min(1,portion)*270);
        }
        Txt(name, x + 16, y + 22, 13, muted, true);
        Title54(g,value,new Rectangle(x+13,y+35,portion>=0?137:179,42),21,white);
        if (portion >= 0)
        {
            Line(x + 18, y + 85, x + 187, y + 85, stroke, 5);
            Line(x + 18, y + 85, x + 18 + (float)Math.Min(1, portion) * 169, y + 85, tone, 5);
        }
    }

    void Monitor42()
    {
        Heading56("Rendimiento",0,254,62,mint);
        Dot(333,96,4,stale60?C(0xffaf65):stamp60>0?mint:muted);
        Chip("Análisis",347,78,155,OpenPerformance128,false,0xe9d9,37);
        string[] tabs =
        {
            "Resumen",
            "Sensores",
            "Sesiones"
        };
        for (int i = 0; i < 3; i++)
        {
            int n = i;
            Chip(tabs[i], 525 + i * 125, 78, 118, () =>
            {
                metricsPage = n;
                Enter56();
                Render();
            }, metricsPage == n);
        }

        if (metricsPage == 2)
        {
            object o;
            var history = snapshot.TryGetValue("history", out o) ? o as System.Collections.IList : null;
            var historyRows = history == null ? null : history.Cast<object>().ToArray();
            if (historyRows == null || historyRows.Length == 0)
            {
                Box(26, 140, 867, 178, 18, card, stroke);
                Txt("Aún no hay partidas guardadas", 26, 207, 20, white, true, 867);
                Txt("Al terminar una partida aparecerán su duración y los datos disponibles.", 26, 248, 15, muted, false, 867);
            }
            else
                for (int i = 0; i < Math.Min(6, historyRows.Length - 6 * historyPage); i++)
                {
                    Surface53(26,138+i*58,867,49,i%2==0?lav:mint,false);
                    Emblem55(g,6,37,144+i*58,37);
                    Title54(g,historyRows[i + 6 * historyPage].ToString(),new Rectangle(81,141+i*58,797,43),15,white);
                }

            if (historyRows != null && historyRows.Length > 6)
            {
                Txt("Página " + (historyPage + 1) + " de " + ((historyRows.Length + 5) / 6), 29, 516, 14, muted);
                if (historyPage > 0)
                    Chip("Anterior", 639, 497, 121, () =>
                    {
                        historyPage--;
                        Render();
                    });
                if ((historyPage + 1) * 6 < historyRows.Length)
                    Chip("Siguiente", 769, 497, 122, () =>
                    {
                        historyPage++;
                        Render();
                    }, true);
            }

            return;
        }

        if (metricsPage == 1)
        {
            string[] ids =
            {
                "cpuTemp",
                "gpuTemp",
                "cpuPower",
                "watts",
                "fan",
                "rpm",
                "pump",
                "download",
                "down",
                "up",
                "fps",
                "low"
            };
            string[] names =
            {
                "Temperatura CPU",
                "Temperatura GPU",
                "Potencia CPU",
                "Potencia GPU",
                "Ventilador GPU",
                "Ventilador",
                "Bomba",
                "Descarga Steam",
                "Bajada",
                "Subida",
                "FPS",
                "1 % low"
            };
            string[] units =
            {
                " °C",
                " °C",
                " W",
                " W",
                " %",
                " RPM",
                " RPM",
                " %",
                " Mbps",
                " Mbps",
                "",
                " FPS"
            };
            for (int i = 0; i < ids.Length; i++)
                {
                int xx=26+i%4*220,yy=140+i/4*120;
                string read55=Value42(ids[i],units[i]);
                Color shade=read55=="—"?muted:i<4?C(0xffaccb):i<8?mint:C(0x8acbff);
                Surface53(xx,yy,207,105,shade,false);
                Title54(g,names[i],new Rectangle(xx+12,yy+9,178,27),14,shade);
                Title54(g,read55,new Rectangle(xx+12,yy+39,136,46),21,white);
                Emblem55(g,i<2?3:i<4?0:i<7?7:i<10?2:6,xx+148,yy+40,46);
            }
            Txt("—   El sensor o el juego no ha proporcionado esta lectura.", 30, 522, 14, muted);
            return;
        }

        var blue = C(0x76baff);
        var rose = C(0xff9dcb);
        Gauge42(26, 135, "CPU", Value42("cpu", " %"), Read42("cpu") / 100, lav);
        Gauge42(246, 135, "GPU", Value42("gpu", " %"), Read42("gpu") / 100, mint);
        Gauge42(466, 135, "RAM", Value42("ram") + " / " + Value42("ramMax", " GB"), Read42("ram") / Math.Max(1, Read42("ramMax")), blue);
        Gauge42(686, 135, "VRAM", Value42("vram") + " / " + Value42("vramMax", " GB"), Read42("vram") / Math.Max(1, Read42("vramMax")), rose);
        Surface53(26,255,538,285,lav,false);
        Txt("Actividad", 45, 286, 18, white, true);
        Dot(388, 287, 4, lav);
        Txt("CPU", 400, 286, 13, muted, true);
        Dot(465, 287, 4, mint);
        Txt("GPU", 477, 286, 13, muted, true);
        for (int j = 0; j < 5; j++)
        {
            int y = 326 + 40 * j;
            Line(85, y, 539, y, stroke);
            Txt((100 - 25 * j) + "%", 40, y, 12, muted);
        }

        Curve56(0,lav);
        Curve56(1,mint);
        Txt(curves.Count < 2 ? "Recogiendo muestras…" : "Últimas " + curves.Count + " muestras", 45, 515, 13, muted);
        Txt("Ahora", 493, 515, 13, muted);
        Surface53(578,255,315,285,mint,false);
        Title54(g,gameTitle==""?"Escritorio":gameTitle,new Rectangle(595,264,280,50),18,white);
        string[] captions =
        {
            "FPS",
            "Temperatura GPU",
            "Potencia GPU",
            "Bajada",
            "Subida",
            "Mando"
        };
        string[] values =
        {
            Value42("fps"),
            Value42("gpuTemp", " °C"),
            Value42("watts", " W"),
            Value42("down", " Mbps"),
            Value42("up", " Mbps"),
            Value42("pad")
        };
        for (int i = 0; i < 6; i++)
        {
            Txt(captions[i], 598, 335 + 34 * i, 14, muted);
            Title54(g,values[i],new Rectangle(731,319+34*i,145,33),14,white,true);
        }
    }

    void Library42()
    {
        Heading56("Biblioteca",6,209,117,C(0x76d6ff));
        if (findGame != null && findGame.Visible)
        {
            Box(351, 77, 372, 38, 10, card, lav);
            Ico(0xe721, 370, 96, 16, lav);
            Chip("×", 670, 80, 48, EndSearch42, false, 0, 32);
        }
        else
            Chip("Buscar juego    Ctrl + F", 493, 78, 230, StartSearch42, false, 0xe721);
        if(library.Any(x=>x.id=="console"))Chip("Playnite", 733, 78, 159, () => Launch42("console"), true, 0xe80f);
        for (int i = 0; i < libraryFilters.Length; i++)
        {
            int n = i;
            Chip(i==4&&filterIndex==4?Fit42(source80,13):libraryFilters[i], 26 + 145 * i, 131, 137, () =>
            {
                if(n==4){ChooseSource80();return;}
                filterIndex = n;
                libraryPage = 0;
                Render();
            }, i == filterIndex);
        }

        string query = findGame == null ? "" : findGame.Text.Trim();
        var list = LibraryPage80(query);
        int pages = Math.Max(1, (list.Length + 8) / 9);
        libraryPage = Math.Min(libraryPage, pages - 1);
        if (list.Length == 0)
            Txt(query != "" ? "No hay coincidencias. Prueba con otro título." : filterIndex == 1 ? "Marca favoritos en tu móvil o en Editar Deck." : "No hay títulos en esta categoría.", 26, 315, 17, muted, true, 867);
        for (int i = 0; i < 9 && i + 9 * libraryPage < list.Length; i++)
        {
            int x = 26 + 292 * (i % 3), y = 187 + 99 * (i / 3);
            var app = list[i + 9 * libraryPage];
            bool hot = Hit(x, y, 281, 87, () => Launch42(app.installed&&!app.downloading?app.id:"console",app.review127?app:null));
            bool fav = favOrder.Contains(app.id)||app.favorite;
            Surface53(x,y,281,87,app.source=="Steam"?C(0x87c5ff):app.source=="Epic"?mint:lav,hot);
            Color ink = app.source == "Steam" ? C(0x87c5ff) : app.source == "Epic" ? mint : lav;
            GameCard80(app,x,y,fav,ink);
        }

        Txt(list.Length + " accesos   ·   Página " + (libraryPage + 1) + " de " + pages, 29, 515, 14, muted);
        if (libraryPage > 0)
            Chip("Anterior", 639, 497, 121, () =>
            {
                libraryPage--;
                Render();
            });
        if (libraryPage + 1 < pages)
            Chip("Siguiente", 769, 497, 122, () =>
            {
                libraryPage++;
                Render();
            }, true);
    }

    void Launch42(string id,Shortcut review=null)
    {
        try
        {
            if (review!=null?!Review127(review):!OpenApp(id))
                throw new InvalidOperationException();
        }
        catch
        {
            MessageBox.Show("No se pudo abrir este acceso. Comprueba la instalación del juego.");
        }
    }

    void Tools42()
    {
        Heading56("Modos y herramientas",2,353,125,C(0xfca7d3));
        Chip("Mi equipo",503,77,180,OpenModules110,false,0xe7f4,39);
        Chip("Diagnóstico",697,77,195,ShowHealth80,true,0xe9d9,39);
        string[] modes42 =
        {
            "Gaming",
            "Competitivo",
            "Programación",
            "Cine",
            "Nocturno",
            "Streaming",
            "Consola"
        };
        for (int i = 0; i < modes42.Length; i++)
        {
            int n = i;
            Chip(modes42[i], 26 + 124 * i, 131, 118, () =>
            {
                try
                {
                    Profile4(Presets[n], true);
                }
                catch
                {
                    MessageBox.Show("El modo no se pudo aplicar por completo.");
                }
            }, preset == Presets[i], 0, 42);
        }

        string[] titles =
        {
            "Luz reactiva",
            "Vista 3D",
            "Perfiles inteligentes",
            "Efectos",
            "Apariencia",
            "Mantenimiento",
        };
        string[] details =
        {
            "Audio, temperatura y eventos",
            "Personalizar zonas del equipo",
            "Audio, luces, mando y energía",
            "Color y movimiento",
            "Paletas y símbolos del mando",
            "Copias, actualizaciones y ayuda",
        };
        int[] glyphs =
        {
            0xe793,
            0xe7fc,
            0xe77b,
            0xe790,
            0xe7fc,
            0xe74e,
        };
        Action[] actions =
        {
            OpenPanel,
            OpenModel,
            OpenSmart115,
            EffectsMenu,
            () =>
            {
                Appearance62();
            },
            Maintenance80,
        };
        for (int i = 0; i < actions.Length; i++)
        {
            int n = i, x = 26 + 292 * (i % 3), y = 196 + 164 * (i / 3);
            bool hot = Hit(x, y, 281, 151, () =>
            {
                try
                {
                    actions[n]();
                }
                catch
                {
                    MessageBox.Show("Esta acción no está disponible en este equipo.");
                }
            });
            Color tint53=C(hues55[i]);
            Surface53(x,y,281,151,tint53,hot);
            Emblem55(g,new[]{0,3,6,2,1,7}[i],x+15,y+12,54);
            Ico(0xe76c,x+244,y+25,12,tint53);

            Title54(g,titles[i],new Rectangle(x+20,y+67,245,32),17,white);
            Title54(g,details[i],new Rectangle(x+20,y+99,245,42),14,C(0xc4cce4));
        }
    }
}
