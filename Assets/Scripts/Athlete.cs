using System;
using System.Text;
namespace KickAndBall {
    // The number on a shirt is unrelated to the player's place in the order.
    [Serializable]
    internal struct Athlete : IEquatable<Athlete> {
        public string name;
        public int number,style,hair,eyes;
        public const int Styles=3, Hairs=6, Eyes=6, NameLimit=5;
        public static Athlete Original=>new Athlete{name="호두",number=7};
        public string Shirt=>number.ToString("D2",System.Globalization.CultureInfo.InvariantCulture);
        public bool StandardArt=>style==0&&hair==0&&eyes==0&&number==7;
        public bool SameArt(Athlete other)=>number==other.number&&style==other.style&&hair==other.hair&&eyes==other.eyes;
        public bool Equals(Athlete other)=>name==other.name&&SameArt(other);
        public bool Valid=>number>=1&&number<=99&&style>=0&&style<Styles&&hair>=0&&hair<Hairs&&eyes>=0&&eyes<Eyes&&
            CleanName(name,out var normalized)&&normalized==name;
        public static bool CleanName(string value,out string normalized){
            normalized="";
            if(string.IsNullOrWhiteSpace(value)||value.Length>64)return false;
            string s;
            try{s=value.Trim().Normalize(NormalizationForm.FormC);}
            catch(ArgumentException){return false;}
            if(s.Length<1||s.Length>NameLimit)return false;
            foreach(char ch in s)if(!((ch>='가'&&ch<='힣')||(ch>='0'&&ch<='9')||
                (ch>='a'&&ch<='z')||(ch>='A'&&ch<='Z')))return false;
            normalized=s;return true;
        }
        public static bool ReadNumber(string value,out int number){
            number=0;
            if(string.IsNullOrEmpty(value)||value.Length>2)return false;
            foreach(char c in value){
                if(c<'0'||c>'9')return false;
                number=number*10+c-'0';
            }
            return number>=1&&number<=99;
        }
    }
}
