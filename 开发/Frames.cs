using System;
using System.IO;
using System.Text;
namespace NineWeave {
    public static class Frames {
        public static int Sync(int nativeIndex,int nativeTotal,int suppliedTotal){
            if(nativeTotal<1 || suppliedTotal<1)throw new ArgumentOutOfRangeException();
            if(nativeTotal==1 || suppliedTotal==1)return 0;
            return (int)Math.Round(Math.Max(0,Math.Min(nativeIndex,nativeTotal-1))*(suppliedTotal-1.0)/(nativeTotal-1));
        }
        public static void CheckPng(byte[] data,out int width,out int height){
            if(data.Length<33 || BitConverter.ToUInt64(data,0)!=0x0a1a0a0d474e5089UL ||
               Encoding.ASCII.GetString(data,12,4)!="IHDR")throw new InvalidDataException();
            width=height=0;
            for(int i=0;i<4;i++){width=width*256+data[16+i];height=height*256+data[20+i];}
            if(width<1 || height<1 || width>8192 || height>8192 || width*height>16777216)throw new InvalidDataException();
        }
        public static float[] Pcm(byte[] b,out int channels,out int rate){
            channels=rate=0;
            if(b.Length<44 || b.Length>4194304 || Encoding.ASCII.GetString(b,0,4)!="RIFF" ||
               Encoding.ASCII.GetString(b,8,4)!="WAVE")throw new InvalidDataException();
            for(int i=12;i+8<=b.Length;){
                int n=BitConverter.ToInt32(b,i+4);
                if(n<0 || n>b.Length-i-8)throw new InvalidDataException();
                string name=Encoding.ASCII.GetString(b,i,4);i+=8;
                if(name=="fmt "){
                    if(n<16 || BitConverter.ToUInt16(b,i)!=1 || BitConverter.ToUInt16(b,i+14)!=16)throw new InvalidDataException();
                    channels=BitConverter.ToUInt16(b,i+2);rate=BitConverter.ToInt32(b,i+4);
                    if(channels<1 || channels>2 || rate<8000 || rate>96000)throw new InvalidDataException();
                }else if(name=="data" && channels>0){
                    if(n<2 || n%(2*channels)!=0 || n>rate*channels*20)throw new InvalidDataException();
                    var pcm=new float[n/2];
                    for(int j=0;j<pcm.Length;j++)pcm[j]=BitConverter.ToInt16(b,i+j*2)/32768f;
                    return pcm;
                }
                i+=n+(n&1);
            }
            throw new InvalidDataException();
        }
    }
}
