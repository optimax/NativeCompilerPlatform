unit Corpus.Statements;
{ Every statement (TO-DO-PAS "Aster: The Parser"). Written for these checks. }

interface

procedure Run(const Args: array of string);

implementation

uses
  System.SysUtils, System.Classes;

procedure Run(const Args: array of string);
label
  Again, 99;
var
  I, Total: Integer;
  S: string;
  List: TStringList;
  P: PInteger;
begin
  // Assignments and calls.
  Total := 0;
  S := '';
  P := @Total;
  P^ := 1;
  WriteLn;
  WriteLn('Total: ', Total);

  // Compound and conditional statements.
  begin
    Inc(Total);
    Dec(Total, 2);
  end;
  if Total > 0 then
    S := 'positive'
  else if Total < 0 then
    S := 'negative'
  else
    S := 'zero';
  if Length(Args) = 0 then ;
  case Total of
    0: S := 'none';
    1, 2: S := 'few';
    3..9, 11: begin S := 'some'; end;
  else
    S := 'many';
    Inc(Total);
  end;
  case S[1] of
    'a'..'z': ;
    'A'..'Z': S := LowerCase(S);
    ^H, ^m: S := ^I
  end;

  // Loops.
  for I := 0 to High(Args) do
    Total := Total + Length(Args[I]);
  for I := 10 downto 1 do
    if Odd(I) then Continue else Break;
  for var J := 1 to 3 do
    Inc(Total, J);
  for var K: Integer := 3 downto 1 do
    Dec(Total, K);
  for S in Args do
    WriteLn(S);
  for var Arg: string in Args do
    WriteLn(Arg);
  while Total > 100 do
    Total := Total div 2;
  repeat
    Dec(Total);
    if Total < -5 then Break;
  until Total <= 0;

  // with, try, raise.
  List := TStringList.Create;
  try
    with List do
    begin
      Add('one');
      Sorted := True;
    end;
    with List, List.Strings[0] do ;
    try
      List.Add(IntToStr(Total));
    except
      on E: EConvertError do
        WriteLn(E.Message);
      on EOutOfMemory do
        raise;
    else
      raise Exception.Create('unexpected') at ReturnAddress;
    end;
    try
      Total := Total div (Total - Total);
    except
      Total := 0;
    end;
  finally
    List.Free;
  end;

  // Inline variables and constants (Delphi 10.3).
  var Count := Length(Args);
  var Name: string := 'x';
  var A, B: Integer;
  const Limit = 10;
  const Factor: Double = 2.5;
  A := Count + Limit;
  B := Round(A * Factor);
  WriteLn(Name, B);

  // Labels and goto.
Again:
  Inc(Total);
  if Total < 3 then goto Again;
  goto 99;
99:
  ;
end;

procedure Fast; assembler;
asm
  MOV  EAX, 1
  @@Loop:
  DEC  EAX
  JNZ  @@Loop
end;

end.
