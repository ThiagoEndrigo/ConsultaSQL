using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;

internal static class HighlightRangeTests {
    static readonly string Pattern=(string)typeof(MainForm).GetField("SqlSyntaxPattern",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
    static List<Match> Tokens(string text) { return new List<Match>(Regex.Matches(text,Pattern,RegexOptions.IgnoreCase).CastMatches()); }
    static string Style(List<Match> tokens,int position) {
        foreach(Match m in tokens)if(position>=m.Index&&position<m.Index+m.Length)return m.Value+":"+(position-m.Index);
        return "";
    }
    static void Check(string before,string after) {
        List<Match> oldTokens=Tokens(before),newTokens=Tokens(after);
        int start,end;MainForm.GetSqlHighlightRange(before,oldTokens,after,newTokens,out start,out end);
        if(start<0||end<start||end>after.Length)throw new Exception("Invalid range");
        int prefix=0,limit=Math.Min(before.Length,after.Length);
        while(prefix<limit&&before[prefix]==after[prefix])prefix++;
        int suffix=0;while(suffix<limit-prefix&&before[before.Length-1-suffix]==after[after.Length-1-suffix])suffix++;
        for(int i=0;i<after.Length;i++){
            if(i>=start&&i<end)continue;
            int old=i<prefix?i:i>=after.Length-suffix?i+before.Length-after.Length:-1;
            if(old<0||old>=before.Length||Style(oldTokens,old)!=Style(newTokens,i))
                throw new Exception("Unchanged formatting mismatch: "+before+" -> "+after+" at "+i+" range "+start+".."+end);
        }
    }
    static void Main() {
        string[] samples={"SELECT a FROM t WHERE x = 1;","SELECT 'abc' FROM t; -- test\nUPDATE t SET x=2;","/* hello\nworld */ SELECT 1","SELECT \"quoted\" FROM t",""};
        string[] inserts={"x"," ","'","/*","*/","--","\n","SELECT","",":name","\""};
        var random=new Random(57);
        foreach(string sample in samples){
            Check(sample,sample);
            for(int n=0;n<2500;n++){
                int start=random.Next(sample.Length+1),length=random.Next(sample.Length-start+1);
                string next=sample.Remove(start,length).Insert(start,inserts[random.Next(inserts.Length)]);
                Check(sample,next);
            }
        }
        Console.WriteLine("12,505 highlight range cases passed.");
    }
    static IEnumerable<Match> CastMatches(this MatchCollection matches) { foreach(Match match in matches)yield return match; }
}
