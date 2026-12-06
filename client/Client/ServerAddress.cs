using System;
public sealed partial class SurvivalClient {
    internal static Uri ParseServerUri(string host,int port){
        if(string.IsNullOrWhiteSpace(host)||port<1||port>65535)throw new ArgumentException("Invalid server address");
        host=host.Trim();
        bool explicitScheme=host.Contains("://");
        Uri uri;
        if(!Uri.TryCreate(explicitScheme?host:"wss://"+host,UriKind.Absolute,out uri)||
           (uri.Scheme!="ws"&&uri.Scheme!="wss")||string.IsNullOrEmpty(uri.Host)||!string.IsNullOrEmpty(uri.UserInfo)||!string.IsNullOrEmpty(uri.Fragment))throw new ArgumentException("Use ws:// or wss:// server address");
        var builder=new UriBuilder(uri);builder.Port=port;
        if(!explicitScheme&&uri.IsLoopback)builder.Scheme="ws";
        return builder.Uri;
    }
}
