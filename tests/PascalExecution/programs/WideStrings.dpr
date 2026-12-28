program WideStrings;
{ WideString (TO-DO-PAS "Native Pascal: WideString"), as Delphi's in its values: a string of UTF-16 characters, assigned,
  converted to and from string, AnsiString and a short string, joined with +, compared, indexed and written in place
  (the variable it was copied from keeping its characters), Length, SetLength, Copy, Pos, Delete and Insert, PWideChar
  of it, a parameter (by value, const and var), a function's result, a record's field and a class's, an array of them,
  Write of it, a case over it, and its type information's kind. }
uses
  SysUtils, TypInfo;

type
  TNamed = record
    Name: WideString;
  end;

  TBox = class
    Text: WideString;
  end;

function Twice(const W: WideString): WideString;
begin
  Result := W + W;
end;

procedure Append(var W: WideString; C: WideChar);
begin
  W := W + C;
end;

function Count(W: WideString): Integer;
begin
  W := W + '!';
  Result := Length(W);
end;

var
  W, V: WideString;
  S: string;
  A: AnsiString;
  Short: string[10];
  P: PWideChar;
  R: TNamed;
  Box: TBox;
  List: array of WideString;
  I: Integer;

begin
  W := 'Grüße';
  WriteLn(W, ' ', Length(W));
  S := W;
  W := 'π ≈ 3.14';
  WriteLn(S, ' | ', W);
  V := W;
  V[1] := 'P';
  WriteLn(W, ' | ', V);
  A := W;
  WriteLn(Length(A) > 0, ' ', string(A) = 'π ≈ 3.14');
  W := WideString(A);
  Short := 'short';
  W := Short;
  WriteLn(W, ' ', W = 'short', ' ', W < 'shorter', ' ', W > 'Short');
  W := W + ' ' + S + #$263A;
  WriteLn(W, ' ', Length(W));
  WriteLn(Pos(WideString('Grü'), W), ' ', Copy(W, 7, 5), ' ', UpperCase(W));
  Delete(W, 1, 6);
  Insert('<', W, 1);
  SetLength(W, 4);
  WriteLn(W);
  P := PWideChar(W);
  WriteLn(P[0], P[1], ' ', Length(string(P)));
  W := Twice('ab');
  Append(W, 'c');
  WriteLn(W, ' ', Count(W), ' ', W);
  R.Name := 'record';
  Box := TBox.Create;
  Box.Text := R.Name + ' and object';
  WriteLn(Box.Text);
  Box.Free;
  SetLength(List, 3);
  for I := 0 to High(List) do
    List[I] := WideString(IntToStr(I * I));
  WriteLn(List[0] + List[1] + List[2]);
  case W of
    'abab': WriteLn('no');
    'ababc': WriteLn('case ababc');
  end;
  W := '';
  WriteLn(Length(W), ' ', W = '', ' ', Pointer(W) = nil);
  WriteLn(GetEnumName(TypeInfo(TTypeKind), Ord(PTypeInfo(TypeInfo(WideString))^.Kind)));
end.

(* Output:
Grüße 5
Grüße | π ≈ 3.14
π ≈ 3.14 | P ≈ 3.14
TRUE FALSE
short TRUE TRUE TRUE
short Grüße☺ 12
7 Grüße SHORT GRüßE☺
<Grü
<G 4
ababc 6 ababc
record and object
014
case ababc
0 TRUE TRUE
tkWString
*)
