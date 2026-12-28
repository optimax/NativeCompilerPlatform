program WideStrUtils;
{ System.WideStrUtils' routines of PWideChar (TO-DO-PAS "Compile VCL: System.MaskUtils and System.WideStrUtils"), of
  which Vcl.Dialogs calls WStrPLCopy: WStrLen, WStrEnd, WStrCopy, WStrCat, WStrLCopy, WStrPCopy and WStrPLCopy of a
  WideString (at most MaxLen characters, an empty one, MaxLen 0), WStrMove overlapping either way, WStrScan (#0's the
  end), WStrPos (nil for none, an empty string and nil), WStrComp's differences, and WStrAlloc, WStrBufSize, WStrNew
  (nil for nil) and WStrDispose (nil too); WStrPLCopy into memory of the size Vcl.Dialogs allocates, as it does. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.WideStrUtils;

function Show(P: PWideChar): string;
begin
  if P = nil then
    Result := 'nil'
  else
    Result := '[' + string(P) + ']';
end;

{ As Vcl.Dialogs makes a PWideChar of a string for the shell: room for its characters and a #0. }
function NewWideCopy(const S: string): PWideChar;
var
  Len: Integer;
begin
  Len := Length(S);
  GetMem(Result, (Len + 1) * SizeOf(WideChar));
  Result := WStrPLCopy(Result, S, Len);
end;

var
  Buf: array[0..63] of WideChar;
  P, Q: PWideChar;
  W: WideString;
begin
  WriteLn('len ', WStrLen('hello'), ' ', WStrLen(''));
  P := WStrAlloc(10);
  WriteLn('bufsize ', WStrBufSize(P));
  WStrCopy(P, 'abc');
  WriteLn('copy ', Show(P), ' end ', WStrEnd(P) - P);
  WStrCat(P, 'de');
  WriteLn('cat ', Show(P));
  Q := WStrNew(P);
  WriteLn('new ', Show(Q), ' ', WStrBufSize(Q));
  WStrDispose(Q);
  WriteLn('new nil ', Show(WStrNew(nil)));
  Q := WStrNew('');
  WriteLn('new empty ', Show(Q), ' ', WStrBufSize(Q));
  WStrDispose(Q);
  WStrDispose(nil);
  WStrDispose(P);
  FillChar(Buf, SizeOf(Buf), Ord('*'));
  WStrLCopy(Buf, 'abcdef', 3);
  WriteLn('lcopy ', Show(Buf), ' ', Ord(Buf[4]));
  WStrLCopy(Buf, 'ab', 5);
  WriteLn('lcopy ', Show(Buf));
  WStrLCopy(Buf, 'abc', 0);
  WriteLn('lcopy 0 ', Show(Buf));
  W := 'wide string';
  WStrPCopy(Buf, W);
  WriteLn('pcopy ', Show(Buf));
  WStrPLCopy(Buf, W, 4);
  WriteLn('plcopy ', Show(Buf));
  WStrPLCopy(Buf, W, 40);
  WriteLn('plcopy ', Show(Buf));
  WStrPLCopy(Buf, '', 4);
  WriteLn('plcopy empty ', Show(Buf));
  WStrCopy(Buf, '0123456789');
  WStrMove(@Buf[2], Buf, 5);
  WriteLn('move up ', Show(Buf));
  WStrCopy(Buf, '0123456789');
  WStrMove(Buf, @Buf[2], 5);
  WriteLn('move down ', Show(Buf));
  WStrCopy(Buf, 'hello world');
  WriteLn('scan ', Show(WStrScan(Buf, 'o')), ' ', Show(WStrScan(Buf, 'z')), ' ', WStrScan(Buf, #0) - PWideChar(@Buf[0]));
  WriteLn('pos ', Show(WStrPos(Buf, 'wor')), ' ', Show(WStrPos(Buf, 'xyz')), ' ', Show(WStrPos(Buf, '')), ' ',
    Show(WStrPos(Buf, 'hello world!')), ' ', Show(WStrPos(nil, 'a')), ' ', Show(WStrPos(Buf, nil)));
  WriteLn('comp ', WStrComp('abc', 'abc'), ' ', WStrComp('abc', 'abd'), ' ', WStrComp('abd', 'abc'), ' ', WStrComp('ab', 'abc'), ' ',
    WStrComp('abc', 'ab'), ' ', WStrComp('', ''), ' ', WStrComp('a', 'A'), ' ', WStrComp('Z', 'a'), ' ', WStrComp('', 'x'));
  P := NewWideCopy('C:\Folder\File name.txt');
  WriteLn('shell ', Show(P), ' ', WStrLen(P));
  FreeMem(P);
  P := NewWideCopy('');
  WriteLn('shell empty ', Show(P), ' ', WStrLen(P));
  FreeMem(P);
end.

(* Output:
len 5 0
bufsize 10
copy [abc] end 3
cat [abcde]
new [abcde] 6
new nil nil
new empty [] 1
lcopy [abc] 10794
lcopy [ab]
lcopy 0 []
pcopy [wide string]
plcopy [wide]
plcopy [wide string]
plcopy empty []
move up [0101234789]
move down [2345656789]
scan [o world] nil 11
pos [world] nil nil nil nil nil
comp 0 -1 1 -99 99 0 32 -7 -120
shell [C:\Folder\File name.txt] 23
shell empty [] 0
*)
