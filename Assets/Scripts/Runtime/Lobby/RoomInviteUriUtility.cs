namespace Runtime.Lobby
{
  using System;
  
  #if UNITY_WEBGL && !UNITY_EDITOR
    using UnityEngine;
  #endif

  public static class RoomInviteUriUtility
  {
    private const char FragmentDelimiter = '#';
    private const string HttpScheme = "http";
    private const string HttpsScheme = "https";
    private const int IndexNotFound = -1;
    private const char KeyValueSeparator = '=';
    private const int NextCharOffset = 1;
    private const char PairDelimiter = '&';
    private const char QueryDelimiter = '?';
    private const string RoomPathSegment = "/room/";
    private const string SecureWebSocketScheme = "wss";
    private const char SlashChar = '/';
    private const int StartIndex = 0;
    private const string WebSocketScheme = "ws";

    public const string RoomQueryParameter = "room";

    public static bool TryExtractRoomCodeFromUrl(ReadOnlySpan<char> url , Span<char> destination)
    {
      if(url.IsEmpty || destination.Length < RoomCodeUtility.RoomCodeLength) { return false; }

      int queryStart = url.IndexOf(QueryDelimiter);
      if(queryStart == IndexNotFound) { return false; }

      ReadOnlySpan<char> query = url.Slice(queryStart + NextCharOffset);
      int fragmentIndex = query.IndexOf(FragmentDelimiter);
      if(fragmentIndex != IndexNotFound) { query = query.Slice(StartIndex , fragmentIndex); }

      while(!query.IsEmpty)
      {
        int nextAmpersand = query.IndexOf(PairDelimiter);
        ReadOnlySpan<char> pair = nextAmpersand == IndexNotFound ? query : query.Slice(StartIndex , nextAmpersand);
        query = nextAmpersand == IndexNotFound ? ReadOnlySpan<char>.Empty : query.Slice(nextAmpersand + NextCharOffset);

        int separatorIndex = pair.IndexOf(KeyValueSeparator);
        if(separatorIndex == IndexNotFound) { continue; }

        ReadOnlySpan<char> key = pair.Slice(StartIndex , separatorIndex);
        if(!key.Equals(RoomQueryParameter.AsSpan() , StringComparison.OrdinalIgnoreCase)) { continue; }

        ReadOnlySpan<char> rawValue = pair.Slice(separatorIndex + NextCharOffset);
        return RoomCodeUtility.TryNormalise(rawValue , destination);
      }

      return false;
    }

    public static bool TryBuildInviteUrl(string webAppBaseUrl , ReadOnlySpan<char> roomCode , out string inviteUrl)
    {
      inviteUrl = null;
      if(string.IsNullOrWhiteSpace(webAppBaseUrl) || !Uri.TryCreate(webAppBaseUrl , UriKind.Absolute , out Uri parsedUri)) { return false; }

      bool validHttpScheme = string.Equals(parsedUri.Scheme , HttpScheme , StringComparison.OrdinalIgnoreCase) || string.Equals(parsedUri.Scheme , HttpsScheme , StringComparison.OrdinalIgnoreCase);
      if(!validHttpScheme) { return false; }

      Span<char> normalisedCode = stackalloc char[RoomCodeUtility.RoomCodeLength];
      if(!RoomCodeUtility.TryNormalise(roomCode , normalisedCode)) { return false; }

      string trimmed = webAppBaseUrl.Trim();
      int fragmentIndex = trimmed.IndexOf(FragmentDelimiter);
      if(fragmentIndex != IndexNotFound) { trimmed = trimmed.Substring(StartIndex , fragmentIndex); }

      char joinChar = trimmed.IndexOf(QueryDelimiter) == IndexNotFound ? QueryDelimiter : PairDelimiter;
      inviteUrl = $"{trimmed}{joinChar}{RoomQueryParameter}={new string(normalisedCode)}";
      return true;
    }

    public static bool TryBuildRelayWebSocketUri(string relayBaseUrl , ReadOnlySpan<char> roomCode , out string webSocketUri)
    {
      webSocketUri = null;
      if(string.IsNullOrWhiteSpace(relayBaseUrl) || !Uri.TryCreate(relayBaseUrl , UriKind.Absolute , out Uri parsedUri)) { return false; }

      bool validWsScheme = string.Equals(parsedUri.Scheme , WebSocketScheme , StringComparison.OrdinalIgnoreCase) || string.Equals(parsedUri.Scheme , SecureWebSocketScheme , StringComparison.OrdinalIgnoreCase);
      if(!validWsScheme) { return false; }

      Span<char> normalisedCode = stackalloc char[RoomCodeUtility.RoomCodeLength];
      if(!RoomCodeUtility.TryNormalise(roomCode , normalisedCode)) { return false; }

      string trimmedBase = relayBaseUrl.Trim().TrimEnd(SlashChar);
      webSocketUri = $"{trimmedBase}{RoomPathSegment}{new string(normalisedCode)}";
      return true;
    }

    public static bool TryGetBrowserInviteRoomCode(Span<char> destination)
    {
      #if UNITY_WEBGL && !UNITY_EDITOR
            string absoluteUrl = Application.absoluteURL;
            return !string.IsNullOrEmpty(absoluteUrl) && TryExtractRoomCodeFromUrl(absoluteUrl.AsSpan() , destination);
      #else
            return false;
      #endif
    }
  }
}