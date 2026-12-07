using System;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;

namespace BabelBlockout.Narrative
{
    // Imported verbatim from 3036_script.txt. Stage directions are installation metadata, never dialogue.
    public sealed class ScriptDialogueBook : ScriptableObject
    {
        public string[] museum, arrival, oldUnknown, oldEnglish, shortUnknown, shortEnglish, tallUnknown, tallEnglish, god, farewell;
        static readonly string[] receiveNotes = {
            "The elders left us these pages. We built the tower to honor God.",
            "Take them to God with the five shards. Let him see what we meant."
        };
        static readonly string[] offerNotes = {
            "You offer the five language shards and the elder’s diary to God.",
            "You unfold the drawing of the tower for him."
        };
        public Texture2D diary, drawing;
        public TMP_FontAsset primaryFont, combiningFont;
        public string[] Section(string id) => id switch {
            "museum"=>museum,"arrival"=>arrival,"oldUnknown"=>oldUnknown,"oldEnglish"=>oldEnglish,
            "shortUnknown"=>shortUnknown,"shortEnglish"=>shortEnglish,"tallUnknown"=>tallUnknown,"tallEnglish"=>tallEnglish,
            "receiveNotes"=>receiveNotes,"offerNotes"=>offerNotes,"god"=>god,"farewell"=>farewell,_=>throw new ArgumentException(id)
        };
        public string Display(string raw)
        {
            // A combining cluster needs its base and marks from the SAME font for GPOS mark/mkmk.
            // Ordinary unmarked text stays Mushin. Parsed text remains exactly the source string.
            if(!MaterialReferenceManager.TryGetFontAsset(combiningFont.hashCode,out _))MaterialReferenceManager.AddFontAsset(combiningFont);
            var output=new StringBuilder();var elements=StringInfo.GetTextElementEnumerator(raw);bool hasMarks=false;
            while(elements.MoveNext()){
                string cluster=elements.GetTextElement();bool marked=false;
                foreach(char c in cluster){var category=CharUnicodeInfo.GetUnicodeCategory(c);if(category==UnicodeCategory.NonSpacingMark||category==UnicodeCategory.SpacingCombiningMark||category==UnicodeCategory.EnclosingMark)marked=true;}
                if(marked)hasMarks=true;
                if(marked)output.Append("<nobr><font=\"").Append(combiningFont.name).Append("\">").Append(cluster).Append("</font></nobr>");else output.Append(cluster);
            }
            // Enlarge the entire garbled sentence uniformly, including any unmarked Mushin letters.
            return hasMarks?"<size=200%>"+output+"</size>":output.ToString();
        }
    }
}
