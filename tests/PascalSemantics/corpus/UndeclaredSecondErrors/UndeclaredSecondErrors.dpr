program UndeclaredSecondErrors;
{ A name no scope declares beside its uses after its E2003, as dcc64 37.0 takes it: on the right of + or a comparison
  beside an enumeration, a Boolean, a set, a class reference, a procedural value, an interface or an array E2008, beside
  a string of any kind by another operator E2015; in a set's bracketed list an Integer as the first element, of the
  list's type later; given to a var or out parameter E2033 naming 'erroneous type', in parentheses E2197; as a case
  label a 0; given to System's functions, their call of the type dcc64 gives it. The errors stand more than 10 columns
  after the name, so that dcc64's flood control leaves none out (TO-DO-PAS "Native Pascal: A Second Error Beside an
  Undeclared Name's Uses, as dcc64"). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

type
  TE = (ea, eb, ec);
  TS = set of TE;
  TCs = set of AnsiChar;
  TProc = procedure;
  TDyn = array of Integer;
  TSt = array[0..1] of Integer;

procedure TakeSet(X: TS);
begin
end;

procedure TakeVar(var X: Integer);
begin
end;

procedure TakeOut(out X: TE);
begin
end;

procedure TakeUntyped(var X);
begin
end;

var
  E: TE;
  Es: TS;
  Cs: TCs;
  B: Boolean;
  K: TClass;
  F: TProc;
  A: TDyn;
  St: TSt;
  II: IInterface;
  S: string;
  WS: WideString;
  I: Integer;
  C: AnsiChar;

begin
  B := E = Foo              ;
  B := Es <> Foo              ;
  B := B >= Foo              ;
  K := K + Foo              ;
  B := F = Foo              ;
  B := A <> Foo              ;
  B := St = Foo              ;
  B := II = Foo              ;
  B := ea < (Foo)              ;
  B := E = not Foo              ;
  B := E = -Foo              ;
  if E <> Foo              then
    WriteLn(1);
  E := E - Foo              ;
  S := S - Foo              ;
  WS := WS * Foo              ;
  S := S xor Foo              ;
  B := S = Foo              ;
  I := I + Foo              ;
  Es := [Foo              , ea];
  Es := [ea, Foo              ];
  B := E in [Foo              ];
  Es := Es + [Foo              ];
  Es := [Foo              ];
  Es := [Foo              ..eb];
  Es := [ea..Foo              ];
  Es := [Foo, Foo              ];
  B := Es = [Foo              , ea];
  Cs := [Foo              ];
  Cs := [Foo              , 'a'];
  B := C in [Foo              ];
  TakeSet([Foo              ]);
  TakeSet([Foo              , ea]);
  TakeVar(Foo              );
  TakeVar(Foo[1]              );
  TakeVar((Foo              ));
  TakeOut(Foo              );
  TakeUntyped(Foo              );
  case I of
    0: WriteLn(2);
    Foo              : WriteLn(3);
  end;
  case E of
    eb..Foo              : WriteLn(4);
  end;
  E := Succ(Foo              );
  E := High(Foo              );
  E := Abs(Foo              );
  E := Chr(Foo              );
  E := Odd(Foo              );
  E := Round(Foo              );
  E := Sqrt(Foo              );
  S := Ord(Foo              );
end.
