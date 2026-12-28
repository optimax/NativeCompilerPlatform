program StringKeywordHelped;

{ The keyword string before a dot where a helper extends string (System.SysUtils' TStringHelper), as dcc64 37.0 reads
  it (TO-DO-PAS "Native Pascal: string.X Refused by the Parser as dcc64's"): the helper's member; one it does not give
  E2671, as for any type named before a dot whose helper does not give it (Integer.Gone, TS.Gone of TS = string,
  UnicodeString.Gone, Boolean.Gone), where a value's is E2003 (I.Gone, S.Gone). }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TS = string;

var
  S: string;
  I: Integer;
  B: Boolean;

begin
  S := string.Empty;
  I := string.Empty.Length;
  S := string.Gone;
  I := Integer.Gone;
  S := TS.Gone;
  S := UnicodeString.Gone;
  B := Boolean.Gone;
  I := I.Gone;
  S := S.Gone;
  B := B.Gone;
  WriteLn(S, I, B);
end.
