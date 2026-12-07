using System;
using TMPro;
using UnityEngine;
namespace BabelBlockout.Narrative
{
    public sealed class DialoguePresenter : MonoBehaviour
    {
        public Transform viewer, speaker;
        public TMP_Text subtitle, controls;
        public GameObject bubble, nextButton, skipButton;
        public NpcGuideController actor;
        public float distance=5, readingSeconds;
        public string CurrentLine {get;private set;}
        public bool InRange {get;private set;}
        public bool ReadingTruth {get;private set;}
        public bool IsReading => InRange && readingSeconds>0;
        public bool scriptInstalled, hideAfterScript;
        public bool triggerPaging;
        public GameObject replayButton;
        public bool CanAdvanceFromTrigger=>triggerPaging&&isActiveAndEnabled&&InRange&&viewer!=null&&speaker!=null&&Vector3.Distance(viewer.position,speaker.position)<distance&&bubble!=null&&bubble.activeInHierarchy&&!NarrativePlayerInput.ControlsOpen&&
            !PortalSceneTransition.IsActive&&Time.timeScale>0&&((ScriptMode&&ScriptRunning)||ReadingTruth||(!ScriptMode&&readingSeconds>0));
        public bool LegacyRequested {get;private set;}
        public bool ScriptMode {get;private set;}
        public bool ScriptRunning {get;private set;}
        public string ScriptSection {get;private set;}
        public string RawText {get;private set;}
        public int ScriptPage {get;private set;}
        public event Action<string> ScriptCompleted;
        bool ShowingNotes => ScriptRunning && (ScriptSection=="receiveNotes" || ScriptSection=="offerNotes");
        GodNotePage notePage;
        ScriptDialogueBook scriptBook;
        string[] scriptPages;
        public void LegacyRequestedReset(){LegacyRequested=false;}
        public void BeginScript(ScriptDialogueBook book,string section)
        {
            scriptBook=book;scriptPages=book.Section(section);ScriptSection=section;ScriptPage=0;
            ScriptMode=ScriptRunning=true;LegacyRequested=false;ReadingTruth=false;pendingLine=null;
            subtitle.font=book.primaryFont;ShowScriptPage();
        }
        void ShowScriptPage()
        {
            RawText=scriptPages[ScriptPage];CurrentLine="script:"+ScriptSection+":"+ScriptPage;
            subtitle.text=scriptBook.Display(RawText);readingSeconds=Mathf.Clamp(RawText.Length/10f,3.5f,25f);
            if(actor!=null)actor.SetGesture(NpcGesture.Speak);
        }
        void FinishScript()
        {
            string completed=ScriptSection;ScriptRunning=false;readingSeconds=0;
            TrialProgress.MarkDialogueSeen("script:"+completed+":done");
            if(actor!=null)actor.SetGesture(NpcGesture.Idle);
            ScriptCompleted?.Invoke(completed);
        }
        int truthIndex;
        string pendingLine;
        NarrativeStory.Line line;
        Transform homeSpeaker, homeParent, temporarySpeaker;
        Vector3 homePosition;
        Quaternion homeRotation;
        void Awake(){homeSpeaker=speaker;homeParent=bubble.transform.parent;homePosition=bubble.transform.localPosition;homeRotation=bubble.transform.localRotation;}
        public void UseSpeaker(Transform target)
        {
            if(target==null||target==homeSpeaker){RestoreSpeaker();return;}
            temporarySpeaker=target;speaker=target;
            bubble.transform.SetParent(null,true);
            bubble.transform.position=target.position+target.up*1.05f-target.forward*.7f;
        }
        public void RestoreSpeaker()
        {
            if(temporarySpeaker==null)return;
            temporarySpeaker=null;speaker=homeSpeaker;
            bubble.transform.SetParent(homeParent,false);
            bubble.transform.localPosition=homePosition;bubble.transform.localRotation=homeRotation;
        }
        void OnEnable()=>TrialProgress.ProgressChanged+=RefreshWords;
        void OnDisable(){TrialProgress.ProgressChanged-=RefreshWords;if(notePage!=null)notePage.gameObject.SetActive(false);}
        void OnDestroy(){if(notePage!=null)Destroy(notePage.gameObject);}
        public void Show(string id)
        {
            LegacyRequested=true;ScriptMode=ScriptRunning=false;
            pendingLine=null;ReadingTruth=false;CurrentLine=id;line=NarrativeStory.Load().GetLine(id);readingSeconds=line.seconds;
            RefreshWords();actor.SetGesture(line.gesture);
        }
        public void ShowComfortThen(string id){Show("comfort");pendingLine=id;}
        public void BeginTruth(){truthIndex=0;ShowTruth();}
        void ShowTruth(){Show("truth"+truthIndex);ReadingTruth=true;}
        void RefreshWords(){if(ScriptMode){if(ScriptRunning)subtitle.text=scriptBook.Display(RawText);return;}if(!string.IsNullOrEmpty(CurrentLine))subtitle.text=NarrativeStory.Load().Render(line.text);}
        public void Next()
        {
            if(!InRange||PortalSceneTransition.IsActive)return;
            if(ScriptMode){if(!ScriptRunning)return;if(++ScriptPage>=scriptPages.Length)FinishScript();else ShowScriptPage();return;}
            TrialProgress.MarkDialogueSeen(CurrentLine);
            if(ReadingTruth){if(++truthIndex>5){ReadingTruth=false;readingSeconds=0;TrialProgress.RevealTruth();actor.SetGesture(NpcGesture.Farewell);}else ShowTruth();}
            else if(pendingLine!=null){var next=pendingLine;Show(next);}
            else readingSeconds=0;
        }
        public void SkipTruth(){if(ScriptMode){if(ScriptRunning&&InRange&&!PortalSceneTransition.IsActive){if(ShowingNotes)Next();else FinishScript();}return;}if(!ReadingTruth||!InRange)return;for(int i=0;i<=5;i++)TrialProgress.MarkDialogueSeen("truth"+i);ReadingTruth=false;readingSeconds=0;TrialProgress.RevealTruth();Show("truth5");}
        void Update()
        {
            if(temporarySpeaker!=null&&viewer!=null&&Vector3.Distance(viewer.position,temporarySpeaker.position)>=distance)RestoreSpeaker();
            bool visible=viewer!=null&&speaker!=null&&!PortalSceneTransition.IsActive&&!NarrativePlayerInput.ControlsOpen&&(!scriptInstalled||LegacyRequested||(ScriptMode&&(ScriptRunning||!hideAfterScript)))&&Vector3.Distance(viewer.position,speaker.position)<distance;
            InRange=visible;
            if(bubble.activeSelf!=visible)bubble.SetActive(visible);
            if(visible && ShowingNotes){
                if(notePage==null)notePage=GodNotePage.Create(scriptBook.primaryFont);
                notePage.Show(viewer,speaker,ScriptPage,RawText,ScriptPage==0?scriptBook.diary:scriptBook.drawing);
            }
            else if(notePage!=null)notePage.gameObject.SetActive(false);
            if(!visible)return;
            var away=bubble.transform.position-viewer.position;away.y=0;if(away.sqrMagnitude>.001f)bubble.transform.rotation=Quaternion.LookRotation(away);
            if(nextButton!=null)nextButton.SetActive(!triggerPaging&&(ReadingTruth||(ScriptMode&&ScriptRunning)));
            if(skipButton!=null)skipButton.SetActive(!triggerPaging&&(ReadingTruth||(ScriptMode&&ScriptRunning)));
            if(replayButton!=null)replayButton.SetActive(!ScriptRunning&&!ReadingTruth);
            controls.text=ShowingNotes?"TRIGGER  |  turn the page":triggerPaging?(ScriptRunning||ReadingTruth?"TRIGGER  |  next sentence, or wait":"REPLAY STORY  |  select the paper tab"):
                ScriptMode?(ScriptRunning?"NEXT / SKIP STORY  |  select a paper tab":"REPLAY STORY  |  select the paper tab"):ReadingTruth?"NEXT / SKIP STORY  |  select a paper tab":"REPLAY / HINT  |  select the paper tab";
            if((!ScriptMode&&!Application.isFocused)||Time.timeScale<=0)return;
            if(!ShowingNotes&&readingSeconds>0){readingSeconds-=Time.deltaTime;if(readingSeconds<=0)Next();}
        }
    }
}
