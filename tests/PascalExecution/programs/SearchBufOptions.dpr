program SearchBufOptions;
{ System.StrUtils' SearchBuf and its options, as dcc64 37.0's (TO-DO-PAS "Compile VCL: The Run-Time Library's Names the VCL
  Uses That npas's Units Lack", Vcl.StdActns' TSearchFind): forward from the selection's end and back from its start, with
  and without case, whole words only, each selection from before the buffer to past its end; a letter beyond ASCII found
  in either case. Each line is a buffer, a string searched for and the options (soDown 1, soMatchCase 2, soWholeWord 4),
  then where the match starts for each selection's start and length, '-' where there is none. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.StrUtils;

const
  Buffers: array[0..2] of string = ('Abc aBC abcd', 'xabc b abcx', 'abc' + #$0161 + 'abc' + #$0101 + 'b');
  Searches: array[0..1] of string = ('abc', 'b');

procedure Find(const Buf, Wanted: string; Options: TStringSearchOptions);
var
  P: PChar;
begin
  P := SearchBuf(PChar(Buf), Length(Buf), 0, 0, Wanted, Options);
  if P = nil then WriteLn('nil') else WriteLn(P - PChar(Buf));
end;

var
  B, Q, Start, Len, O: Integer;
  Options: TStringSearchOptions;
  P: PChar;
  Buf, Line: string;
begin
  WriteLn(Ord(High(TStringSeachOption)), ' ', SizeOf(TStringSearchOptions));
  for B := 0 to High(Buffers) do
    for Q := 0 to High(Searches) do
      for O := 0 to 7 do
      begin
        Options := [];
        if O and 1 <> 0 then Include(Options, soDown);
        if O and 2 <> 0 then Include(Options, soMatchCase);
        if O and 4 <> 0 then Include(Options, soWholeWord);
        Buf := Buffers[B];
        Line := Format('%d %d %d:', [B, Q, O]);
        for Start := -1 to Length(Buf) + 1 do
          for Len := 0 to 1 do
          begin
            P := SearchBuf(PChar(Buf), Length(Buf), Start, Len, Searches[Q], Options);
            if P = nil then Line := Line + ' -' else Line := Line + ' ' + IntToStr(P - PChar(Buf));
          end;
        WriteLn(Line);
      end;
  Find('x' + #$E9 + 'A', #$C9 + 'a', [soDown]);
  Find('x' + #$E9 + 'A', #$C9 + 'a', [soDown, soMatchCase]);
  Find('x' + #$0161 + 'z', #$0160 + 'Z', [soDown]);
  Find('word', 'word', [soDown]);
  Find('word', '', [soDown]);
  Find('', 'word', [soDown]);
end.

(* Output:
2 1
0 0 0: - - - - - - 0 0 0 0 0 0 0 0 4 4 4 4 4 4 4 4 8 8 8 8 8 8 8 8
0 0 1: - 0 0 4 4 4 4 4 4 4 4 8 8 8 8 8 8 8 8 - - - - - - - - - - -
0 0 2: - - - - - - - - - - - - - - - - - - - - - - 8 8 8 8 8 8 8 8
0 0 3: - 8 8 8 8 8 8 8 8 8 8 8 8 8 8 8 8 8 8 - - - - - - - - - - -
0 0 4: - - - - - - 0 0 0 0 0 0 0 0 4 4 4 4 4 4 4 4 4 4 4 4 4 4 4 4
0 0 5: - 0 0 4 4 4 4 4 4 4 4 - - - - - - - - - - - - - - - - - - -
0 0 6: - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
0 0 7: - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
0 1 0: - - - - 1 1 1 1 1 1 1 1 5 5 5 5 5 5 5 5 9 9 9 9 9 9 9 9 - -
0 1 1: - 1 1 1 1 5 5 5 5 5 5 5 5 9 9 9 9 9 9 9 9 - - - - - - - - -
0 1 2: - - - - 1 1 1 1 1 1 1 1 1 1 1 1 1 1 1 1 9 9 9 9 9 9 9 9 - -
0 1 3: - 1 1 1 1 9 9 9 9 9 9 9 9 9 9 9 9 9 9 9 9 - - - - - - - - -
0 1 4: - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
0 1 5: - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
0 1 6: - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
0 1 7: - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
1 0 0: - - - - - - - - 1 1 1 1 1 1 1 1 1 1 1 1 7 7 7 7 7 7 7 7
1 0 1: - 1 1 1 1 7 7 7 7 7 7 7 7 7 7 7 7 - - - - - - - - - - -
1 0 2: - - - - - - - - 1 1 1 1 1 1 1 1 1 1 1 1 7 7 7 7 7 7 7 7
1 0 3: - 1 1 1 1 7 7 7 7 7 7 7 7 7 7 7 7 - - - - - - - - - - -
1 0 4: - - - - - - - - - - - - - - - - - - - - - - - - - - - -
1 0 5: - - - - - - - - - - - - - - - - - - - - - - - - - - - -
1 0 6: - - - - - - - - - - - - - - - - - - - - - - - - - - - -
1 0 7: - - - - - - - - - - - - - - - - - - - - - - - - - - - -
1 1 0: - - - - - - 2 2 2 2 2 2 5 5 5 5 5 5 8 8 8 8 8 8 8 8 - -
1 1 1: - 2 2 2 2 2 2 5 5 5 5 5 5 8 8 8 8 8 8 - - - - - - - - -
1 1 2: - - - - - - 2 2 2 2 2 2 5 5 5 5 5 5 8 8 8 8 8 8 8 8 - -
1 1 3: - 2 2 2 2 2 2 5 5 5 5 5 5 8 8 8 8 8 8 - - - - - - - - -
1 1 4: - - - - - - - - - - - - 5 5 5 5 5 5 5 5 5 5 5 5 5 5 - -
1 1 5: - 5 5 5 5 5 5 5 5 5 5 5 5 - - - - - - - - - - - - - - -
1 1 6: - - - - - - - - - - - - 5 5 5 5 5 5 5 5 5 5 5 5 5 5 - -
1 1 7: - 5 5 5 5 5 5 5 5 5 5 5 5 - - - - - - - - - - - - - - -
2 0 0: - - - - - - 0 0 0 0 0 0 0 0 4 4 4 4 4 4 4 4 4 4
2 0 1: - 0 0 4 4 4 4 4 4 4 4 - - - - - - - - - - - - -
2 0 2: - - - - - - 0 0 0 0 0 0 0 0 4 4 4 4 4 4 4 4 4 4
2 0 3: - 0 0 4 4 4 4 4 4 4 4 - - - - - - - - - - - - -
2 0 4: - - - - - - - - - - - - - - - - - - - - - - - -
2 0 5: - - - - - - - - - - - - - - - - - - - - - - - -
2 0 6: - - - - - - - - - - - - - - - - - - - - - - - -
2 0 7: - - - - - - - - - - - - - - - - - - - - - - - -
2 1 0: - - - - 1 1 1 1 1 1 1 1 5 5 5 5 5 5 8 8 8 8 - -
2 1 1: - 1 1 1 1 5 5 5 5 5 5 5 5 8 8 8 8 8 8 - - - - -
2 1 2: - - - - 1 1 1 1 1 1 1 1 5 5 5 5 5 5 8 8 8 8 - -
2 1 3: - 1 1 1 1 5 5 5 5 5 5 5 5 8 8 8 8 8 8 - - - - -
2 1 4: - - - - - - - - - - - - - - - - - - - - - - - -
2 1 5: - - - - - - - - - - - - - - - - - - - - - - - -
2 1 6: - - - - - - - - - - - - - - - - - - - - - - - -
2 1 7: - - - - - - - - - - - - - - - - - - - - - - - -
1
nil
1
0
nil
nil
*)
