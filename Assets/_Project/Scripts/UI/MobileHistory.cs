using UnityEngine;
namespace HealingKnight.UI
{
    internal static class MobileHistory
    {
        public static void Open(Transform parent)
        {
            var panel = UIFactory.Panel(parent,"Historial de NODO",new Color(.13f,.07f,.17f,1));
            UIFactory.Stretch(panel.rectTransform);
            var history = Object.FindAnyObjectByType<NodoBubble>()?.History;
            var label = CartoonUI.Text(panel.transform,"",40,CartoonUI.Cream,false);
            UIFactory.Place(label.rectTransform,Vector2.one*.5f,Vector2.one*.5f,Vector2.zero,new Vector2(1350,600));
            label.enableAutoSizing=true;
            label.fontSizeMin=22;
            int index = (history?.Count ?? 0)-1;
            void Display() => label.text = index < 0 ? "Aún no hay mensajes." : $"{index+1} / {history.Count}\n\n{history[index]}";
            void Button(string name,float x,System.Action click)
            {
                var size = new Vector2(300,80);
                var b = CartoonUI.Button(panel.transform,name,click,size,CartoonUI.Mint,32);
                UIFactory.Place((RectTransform)b.transform,new Vector2(x,.13f),Vector2.one*.5f,Vector2.zero,size);
            }
            Button("Anterior",.23f,() => {if(index>0)index--; Display();});
            Button("Siguiente",.5f,() => {if(history!=null && index+1<history.Count)index++; Display();});
            Button("Volver",.77f,() => Object.Destroy(panel.gameObject));
            Display();
        }
    }
}
