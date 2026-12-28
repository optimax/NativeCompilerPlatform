program StringBuilderRemoveLength;
{ TStringBuilder's capacity after Remove and its Length set beyond the text, as dcc64 37.0's (TO-DO-PAS "Native Pascal:
  TStringBuilder's Remove Capacity and Length Padding as dcc64's", its probes): Remove halves the capacity where the
  length left is at most a quarter of it, once, whatever the capacity (17 to 8, 7 to 3, 1 to 0), and a Remove of no
  characters keeps it; a Length set below the text keeps the capacity, and one set beyond it shows the characters the
  buffer held there before (after a Remove, its tail's; after Clear, the old text), where Delphi never clears them. The
  characters of a buffer never written (a new builder's, or what Length grows it by) are not read here: Delphi's are
  what its memory held, Native Pascal's #0s. Replace of strings never shrinks the capacity, however short the text it
  leaves. dcc64's output. }
uses
  System.SysUtils;

function Shown(SB: TStringBuilder): string;
var
  I: Integer;
begin
  Result := '';
  for I := 0 to SB.Length - 1 do
    if (SB.Chars[I] >= ' ') and (SB.Chars[I] <= '~') then
      Result := Result + SB.Chars[I]
    else
      Result := Result + '#' + IntToStr(Ord(SB.Chars[I]));
end;

procedure RemoveCase(Capacity, Count, Start, Removed: Integer);
var
  SB: TStringBuilder;
  Before: Integer;
begin
  SB := TStringBuilder.Create(Capacity);
  SB.Append(StringOfChar('x', Count));
  Before := SB.Capacity;
  SB.Remove(Start, Removed);
  WriteLn('Remove(', Start, ', ', Removed, ') of ', Count, ' in ', Before, ': ', SB.Length, ' in ', SB.Capacity);
  SB.Free;
end;

procedure ReplaceCase(const Text, OldValue, NewValue: string);
var
  SB: TStringBuilder;
begin
  SB := TStringBuilder.Create;
  SB.Append(Text);
  SB.Replace(OldValue, NewValue);
  WriteLn('Replace(', OldValue, ', ', NewValue, ') of ', Text, ': [', SB.ToString, '] ', SB.Length, ' in ', SB.Capacity);
  SB.Free;
end;

var
  SB: TStringBuilder;
begin
  RemoveCase(16, 6, 0, 2);
  RemoveCase(16, 6, 0, 1);
  RemoveCase(16, 5, 0, 1);
  RemoveCase(16, 16, 0, 12);
  RemoveCase(16, 16, 0, 13);
  RemoveCase(16, 16, 0, 16);
  RemoveCase(64, 64, 0, 63);
  RemoveCase(64, 20, 0, 4);
  RemoveCase(64, 20, 0, 3);
  RemoveCase(100, 30, 5, 5);
  RemoveCase(100, 26, 1, 2);
  RemoveCase(100, 25, 5, 0);
  RemoveCase(1000, 10, 1, 2);
  RemoveCase(7, 7, 0, 6);
  RemoveCase(7, 2, 0, 1);
  RemoveCase(3, 3, 0, 3);
  RemoveCase(1, 1, 0, 1);
  RemoveCase(17, 5, 0, 1);
  RemoveCase(18, 5, 0, 1);
  RemoveCase(33, 9, 0, 1);
  RemoveCase(31, 8, 0, 1);
  SB := TStringBuilder.Create;
  SB.Append('abcdef');
  SB.Length := 2;
  WriteLn('Length 2: ', Shown(SB), ' in ', SB.Capacity);
  SB.Length := 6;
  WriteLn('Length 6: ', Shown(SB), ' in ', SB.Capacity);
  SB.Remove(1, 3);
  WriteLn('Remove(1, 3): ', Shown(SB), ' in ', SB.Capacity);
  SB.Length := 6;
  WriteLn('Length 6: ', Shown(SB), ' in ', SB.Capacity);
  SB.Remove(0, 5);
  WriteLn('Remove(0, 5): ', Shown(SB), ' in ', SB.Capacity);
  SB.Length := 4;
  WriteLn('Length 4: ', Shown(SB), ' in ', SB.Capacity);
  SB.Free;
  SB := TStringBuilder.Create;
  SB.Append('abcdefgh');
  SB.Clear;
  SB.Length := 4;
  WriteLn('Clear, Length 4: ', Shown(SB), ' in ', SB.Capacity);
  SB.Length := 0;
  SB.Append('XY');
  SB.Length := 6;
  WriteLn('Append(XY), Length 6: ', Shown(SB), ' in ', SB.Capacity);
  SB.Free;
  SB := TStringBuilder.Create(4);
  SB.Append('abcd');
  SB.Length := 3;
  SB.Append('Z');
  SB.Length := 1;
  SB.Length := 4;
  WriteLn('Append(Z), Length 4: ', Shown(SB), ' in ', SB.Capacity);
  SB.Free;
  ReplaceCase('abcdef', 'ab', 'xyz');
  ReplaceCase('abcdef', 'abcdef', 'x');
  ReplaceCase('abcdef', 'abcdef', '');
  ReplaceCase('aaaaaaaaaaaaaaaa', 'a', '');
  ReplaceCase('aaaaaaaaaaaaaaaa', 'aa', 'b');
  ReplaceCase('abababababababababab', 'abababababababababab', 'z');
end.
(* Output:
Remove(0, 2) of 6 in 16: 4 in 8
Remove(0, 1) of 6 in 16: 5 in 16
Remove(0, 1) of 5 in 16: 4 in 8
Remove(0, 12) of 16 in 16: 4 in 8
Remove(0, 13) of 16 in 16: 3 in 8
Remove(0, 16) of 16 in 16: 0 in 8
Remove(0, 63) of 64 in 64: 1 in 32
Remove(0, 4) of 20 in 64: 16 in 32
Remove(0, 3) of 20 in 64: 17 in 64
Remove(5, 5) of 30 in 100: 25 in 50
Remove(1, 2) of 26 in 100: 24 in 50
Remove(5, 0) of 25 in 100: 25 in 100
Remove(1, 2) of 10 in 1000: 8 in 500
Remove(0, 6) of 7 in 7: 1 in 3
Remove(0, 1) of 2 in 7: 1 in 3
Remove(0, 3) of 3 in 3: 0 in 1
Remove(0, 1) of 1 in 1: 0 in 0
Remove(0, 1) of 5 in 17: 4 in 8
Remove(0, 1) of 5 in 18: 4 in 9
Remove(0, 1) of 9 in 33: 8 in 16
Remove(0, 1) of 8 in 31: 7 in 15
Length 2: ab in 16
Length 6: abcdef in 16
Remove(1, 3): aef in 8
Length 6: aefdef in 8
Remove(0, 5): f in 4
Length 4: fefd in 4
Clear, Length 4: abcd in 16
Append(XY), Length 6: XYcdef in 16
Append(Z), Length 4: abcZ in 4
Replace(ab, xyz) of abcdef: [xyzcdef] 7 in 16
Replace(abcdef, x) of abcdef: [x] 1 in 16
Replace(abcdef, ) of abcdef: [] 0 in 16
Replace(a, ) of aaaaaaaaaaaaaaaa: [] 0 in 16
Replace(aa, b) of aaaaaaaaaaaaaaaa: [bbbbbbbb] 8 in 16
Replace(abababababababababab, z) of abababababababababab: [z] 1 in 24
*)
