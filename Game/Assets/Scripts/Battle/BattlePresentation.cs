using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Temnolessk.UI;

namespace Temnolessk.Battle
{
    // Presentation only; BattleLogic remains the single source of combat state.
    internal sealed class BattlePresentation
    {
        static readonly Color Gold=new Color(.82f,.66f,.40f), Paper=new Color(.96f,.89f,.75f), Red=new Color(.65f,.14f,.22f);
        static readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        readonly Slider player,enemy;
        readonly TMP_Text log,dice,number;
        readonly RectTransform rollPanel, logContent;
        readonly ScrollRect logScroll;
        readonly Image flash;
        
        
        float targetPlayer,targetEnemy,flashAlpha;
        bool healthInitialized;
        public BattlePresentation(TMP_Text intent,TMP_Text logText,TMP_Text actions,TMP_Text diceText,Slider playerBar,Slider enemyBar,TMP_Text playerLabel,TMP_Text enemyLabel,Transform hand,Button end,TMP_FontAsset body,TMP_FontAsset heading)
        {
            player=playerBar;enemy=enemyBar;log=logText;dice=diceText;
            var canvas=(RectTransform)intent.transform.parent;
            var shade=Panel(canvas,"Combat vignette",0,0,1,1,"vignette",new Color(0,0,0,.15f));shade.SetSiblingIndex(1);
            Label(intent,heading,38,Paper);Place(intent.rectTransform,.29f,.77f,.71f,.885f);PlateBehind(intent.rectTransform,"Intent plate",.28f,.765f,.72f,.89f);
            Label(enemyLabel,heading,36,Paper);Place(enemyLabel.rectTransform,.32f,.92f,.68f,.975f);
            Place((RectTransform)enemy.transform,.32f,.895f,.68f,.92f);PlateBehind(enemyLabel.rectTransform,"Enemy health plate",.30f,.89f,.70f,.985f);canvas.Find("Enemy health plate").SetSiblingIndex(Mathf.Min(enemy.transform.GetSiblingIndex(),enemyLabel.transform.GetSiblingIndex()));
            Label(playerLabel,heading,33,Paper);Place(playerLabel.rectTransform,.035f,.055f,.265f,.11f);
            Place((RectTransform)player.transform,.045f,.035f,.255f,.058f);PlateBehind(playerLabel.rectTransform,"Player health plate",.025f,.022f,.275f,.115f);canvas.Find("Player health plate").SetSiblingIndex(Mathf.Min(player.transform.GetSiblingIndex(),playerLabel.transform.GetSiblingIndex()));
            StyleHealth(player);StyleHealth(enemy);
            // Keep the HP captions above their decorative plates and slider graphics.
            RaiseHealthLabel(playerLabel);
            RaiseHealthLabel(enemyLabel);
            Label(actions,body,32,Paper);Place(actions.rectTransform,.765f,.03f,.975f,.085f);PlateBehind(actions.rectTransform,"Actions plate",.755f,.025f,.985f,.09f);
            Place((RectTransform)end.transform,.755f,.095f,.975f,.172f);StyleButton(end,Resources.Load<Sprite>("TemnolesskGothic/button_hover") ?? SpriteFor("button"));var endLabel=end.GetComponentInChildren<TMP_Text>();Label(endLabel,heading,35,Paper);endLabel.enableAutoSizing=true;endLabel.fontSizeMin=22;endLabel.fontSizeMax=35;
            Place((RectTransform)hand,.27f,.10f,.73f,.45f);var layout=hand.GetComponent<HorizontalLayoutGroup>();if(layout){layout.spacing=26;layout.childAlignment=TextAnchor.MiddleCenter;}
            var oldLog=canvas.Find("LogBackground");if(oldLog)oldLog.gameObject.SetActive(false);
            var logPanel=Panel(canvas,"Battle chronicle",.025f,.46f,.28f,.77f,"panel",new Color(.08f,.04f,.035f,.94f));
            Text(logPanel,"Журнал боя",.08f,.81f,.92f,.96f,heading,34,Gold,TextAlignmentOptions.Center);
            var viewport=Rect(logPanel,"Log viewport",.07f,.07f,.93f,.80f);viewport.gameObject.AddComponent<RectMask2D>();var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
            log.rectTransform.SetParent(viewport,false);logContent=log.rectTransform;logContent.anchorMin=new Vector2(0,1);logContent.anchorMax=new Vector2(1,1);logContent.pivot=new Vector2(.5f,1);logContent.anchoredPosition=Vector2.zero;
            logContent.localScale = Vector3.one;
            logContent.sizeDelta = Vector2.zero;
            log.enableAutoSizing = false;
            log.textWrappingMode = TextWrappingModes.Normal;
            Label(log,body,27,Paper);log.alignment=TextAlignmentOptions.TopLeft;log.margin=new Vector4(4,4,4,4);log.overflowMode=TextOverflowModes.Overflow;
            logScroll=viewport.gameObject.AddComponent<ScrollRect>();logScroll.viewport=viewport;logScroll.content=logContent;logScroll.horizontal=false;logScroll.movementType=ScrollRect.MovementType.Clamped;
            rollPanel=Panel(canvas,"Dice result",.36f,.51f,.64f,.69f,"panel",new Color(.10f,.05f,.04f,.95f));var rollGroup=rollPanel.gameObject.AddComponent<CanvasGroup>();rollGroup.blocksRaycasts=false;rollGroup.interactable=false;
            var die=Panel(rollPanel,"D20",.045f,.14f,.32f,.86f,"dice",Gold);die.GetComponent<Image>().preserveAspect=true;
            number=Text(die,"20",.16f,.16f,.84f,.84f,heading,44,Paper,TextAlignmentOptions.Center);
            dice.rectTransform.SetParent(rollPanel,false);Place(dice.rectTransform,.34f,.07f,.97f,.93f);Label(dice,body,34,Paper);dice.enableAutoSizing=true;dice.fontSizeMin=20;dice.fontSizeMax=34;
            rollPanel.gameObject.SetActive(false);
            flash=Panel(canvas,"Damage flash",0,0,1,1,"vignette",Color.clear).GetComponent<Image>();flash.sprite=null;flash.color=Color.clear;flash.raycastTarget=false;
        }
        static Sprite SpriteFor(string name)
        {
            if(sprites.TryGetValue(name,out var s)&&s)return s;
            var t=Resources.Load<Texture2D>("TemnolesskCombat/"+name);if(!t)return null;
            var border=name=="panel"||name=="button"?new Vector4(32,32,32,32):Vector4.zero;
            s=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,border);sprites[name]=s;return s;
        }
        static RectTransform Rect(Transform parent,string name,float x,float y,float x1,float y1){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);Place(r,x,y,x1,y1);return r;}
        static void Place(RectTransform r,float x,float y,float x1,float y1){r.anchorMin=new Vector2(x,y);r.anchorMax=new Vector2(x1,y1);r.pivot=new Vector2(.5f,.5f);r.offsetMin=r.offsetMax=Vector2.zero;}
        static RectTransform Panel(Transform parent,string name,float x,float y,float x1,float y1,string sprite,Color fallback){var r=Rect(parent,name,x,y,x1,y1);var i=r.gameObject.AddComponent<Image>();i.sprite=SpriteFor(sprite);i.type=i.sprite&&i.sprite.border.sqrMagnitude>0?Image.Type.Sliced:Image.Type.Simple;i.color=i.sprite?Color.white:fallback;i.raycastTarget=false;
            if(sprite=="panel") CinematicSurface.Paint(i,CinematicSurface.Kind.Plate);
            return r;}
        static void PlateBehind(RectTransform target,string name,float x,float y,float x1,float y1){var p=Panel(target.parent,name,x,y,x1,y1,"panel",new Color(.08f,.04f,.035f,.94f));p.SetSiblingIndex(target.GetSiblingIndex());}
        static TMP_Text Text(Transform parent,string value,float x,float y,float x1,float y1,TMP_FontAsset font,float size,Color color,TextAlignmentOptions alignment){var t=Rect(parent,"Text",x,y,x1,y1).gameObject.AddComponent<TextMeshProUGUI>();t.text=value;Label(t,font,size,color);t.alignment=alignment;return t;}
        static void Label(TMP_Text t,TMP_FontAsset font,float size,Color c){if(!t)return;if(font){t.font=font;t.fontSharedMaterial=font.material;}t.fontStyle=FontStyles.Normal;t.fontSize=size;t.color=c;t.raycastTarget=false;t.alignment=TextAlignmentOptions.Center;t.margin=Vector4.zero;}
        static void RaiseHealthLabel(TMP_Text label)
        {
            if (!label) return;
            label.transform.SetAsLastSibling();
            label.enableVertexGradient = false;
            label.color = new Color32(246, 224, 180, 255);
            label.canvasRenderer.SetAlpha(1f);
            label.raycastTarget = false;
        }
        static void StyleButton(Button b,Sprite sprite){var i=b.image;if(i){i.overrideSprite=null;i.sprite=sprite;i.type=sprite&&sprite.border.sqrMagnitude>0?Image.Type.Sliced:Image.Type.Simple;i.color=sprite?Color.white:new Color(.30f,.08f,.13f);i.pixelsPerUnitMultiplier=2f;b.targetGraphic=i;}b.spriteState=new SpriteState();var colors=ColorBlock.defaultColorBlock;colors.normalColor=Color.white;colors.highlightedColor=new Color(1,.95f,.83f);colors.pressedColor=new Color(.73f,.61f,.54f);colors.selectedColor=colors.highlightedColor;colors.disabledColor=new Color(.48f,.44f,.42f,.85f);colors.fadeDuration=.15f;b.colors=colors;b.transition=Selectable.Transition.ColorTint;if(!b.GetComponent<AnimatedButton>())b.gameObject.AddComponent<AnimatedButton>();}
        static Image StyleHealth(Slider s){s.interactable=false;var bg=s.transform.Find("Background")?.GetComponent<Image>();if(bg){bg.sprite=SpriteFor("panel");bg.type=bg.sprite?Image.Type.Sliced:Image.Type.Simple;bg.color=bg.sprite?Color.white:new Color(.15f,.08f,.07f);Place(bg.rectTransform,0,0,1,1);}var fill=s.fillRect.GetComponent<Image>();if(fill){fill.sprite=SpriteFor("health");fill.type=Image.Type.Simple;fill.color=fill.sprite?Color.white:Red;fill.raycastTarget=false;}var area=(RectTransform)s.fillRect.parent;Place(area,.015f,.18f,.985f,.82f);s.transition=Selectable.Transition.None;return fill;}
        public static void StyleCard(Button b,TMP_Text title,TMP_Text info,CardData card,TMP_FontAsset body,TMP_FontAsset heading,int difficulty)
        {
            var r=(RectTransform)b.transform;r.sizeDelta=new Vector2(240,320);
            StyleButton(b,SpriteFor(card.type==CardType.Attack?"card_attack":card.type==CardType.Defense?"card_defense":"card_item"));
            Label(title,heading,34,Paper);title.enableAutoSizing=true;title.fontSizeMin=22;title.fontSizeMax=34;Place(title.rectTransform,.10f,.70f,.90f,.91f);
            Label(info,body,27,Paper);info.enableAutoSizing=true;info.fontSizeMin=20;info.fontSizeMax=27;Place(info.rectTransform,.09f,.07f,.91f,.31f);
            string icon=card.type==CardType.Attack?"sword":card.type==CardType.Item?"flask":card.zone==Zone.Legs||card.zone==Zone.Any?"boot":"shield";
            var iconRect=Panel(r,"Card emblem",.22f,.33f,.78f,.69f,icon,Gold);iconRect.GetComponent<Image>().preserveAspect=true;
            info.text=card.type==CardType.Attack?$"Атака · {ZoneNames.Ru(card.zone)}\n{card.value} урона · Сложность {difficulty}":card.type==CardType.Defense?$"Защита · {ZoneNames.Ru(card.zone)}\nСложность: {difficulty}":$"Предмет\n+{card.value} здоровья";
            Text(r,card.cost+" д.",.75f,.91f,.95f,.99f,body,19,Gold,TextAlignmentOptions.Center);
        }
        public void SetHealth(int p,int pm,int e,int em){bool resetEnemy=!healthInitialized||enemy.maxValue!=em||e>enemy.value;player.maxValue=pm;enemy.maxValue=em;targetPlayer=p;targetEnemy=e;if(!healthInitialized||!DialoguePreferences.Transitions){player.value=p;enemy.value=e;}else if(resetEnemy)enemy.value=e;healthInitialized=true;}
        public void Pulse(bool playerHit){if(DialoguePreferences.Transitions){flashAlpha=playerHit?.24f:.12f;flash.color=new Color(.65f,.04f,.07f,flashAlpha);}}
        public void Tick(){
            if (!measured || logScroll.viewport.rect.size != measuredViewport)
                RefreshLog(log.text, 0);
            if(healthInitialized){float speed=DialoguePreferences.Transitions?45:100000;player.value=Mathf.MoveTowards(player.value,targetPlayer,Time.unscaledDeltaTime*speed);enemy.value=Mathf.MoveTowards(enemy.value,targetEnemy,Time.unscaledDeltaTime*speed);}if(flashAlpha>0){flashAlpha=Mathf.MoveTowards(flashAlpha,0,Time.unscaledDeltaTime*1.1f);flash.color=new Color(.65f,.04f,.07f,flashAlpha);}}
        Vector2 measuredViewport;
        bool measured;

        public void RefreshLog(string text, int removedCharacters)
        {
            var viewport = logScroll.viewport;
            var size = viewport.rect.size;
            float oldRange = measured ? Mathf.Max(0, logContent.rect.height - measuredViewport.y) : 0;
            float offset = logContent.anchoredPosition.y;
            float trimmed = 0;
            if (measured && removedCharacters > 0)
            {
                // Use rendered baselines so a wrapped first entry counts as several rows.
                var info = log.textInfo;
                for (int i = 0; i < info.characterCount; i++)
                {
                    if (info.characterInfo[i].index < removedCharacters) continue;
                    trimmed = info.lineInfo[0].baseline -
                        info.lineInfo[info.characterInfo[i].lineNumber].baseline;
                    break;
                }
            }

            log.text = text;
            if (size.x <= 0 || size.y <= 0) { measured = false; return; }
            logContent.sizeDelta = new Vector2(0, size.y);
            logContent.ForceUpdateRectTransforms();
            log.ForceMeshUpdate();
            // The final line's descender includes actual TMP wrapping and font fallback.
            float height = Mathf.Max(size.y, Mathf.Ceil(log.preferredHeight + 8f));
            var mesh = log.textInfo;
            if (mesh.characterCount > 0 && mesh.lineCount > 0)
                height = Mathf.Max(height, Mathf.Ceil(logContent.rect.yMax -
                    mesh.lineInfo[mesh.lineCount - 1].descender + log.margin.w + 4f));
            logContent.sizeDelta = new Vector2(0, height);
            float next = LogPosition.AfterAppend(oldRange, offset, height - size.y, trimmed);
            logScroll.StopMovement();
            logContent.anchoredPosition = new Vector2(0, next);
            measuredViewport = size;
            measured = true;
        }
        public void ShowRoll(bool show){rollPanel.gameObject.SetActive(show);number.gameObject.SetActive(true);}
        public void RollNumber(int value,bool final){number.text=value.ToString();number.color=final?Paper:Gold;}
        public void ShowOutcome(BattleOutcome outcome){ShowRoll(true);number.gameObject.SetActive(false);dice.text=outcome==BattleOutcome.Win?"<color=#BDD5A4>Победа</color>\nБой завершён":"<color=#F2A6A6>Поражение</color>\nБой завершён";}
    }
}
