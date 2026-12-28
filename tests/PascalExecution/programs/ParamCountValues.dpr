program ParamCountValues;
{ ParamCount and ParamStr given as procedural values (TO-DO-PAS "Native Pascal: ParamCount Given as a Procedural Value"),
  as dcc64 37.0 takes them, System's ordinary functions: assigned to a procedural variable and to a reference to a
  function, given as an argument, in a bracketed list given to an open array of functions, after @, compared with @;
  of overloads of a procedural type and of a value, ParamStr's value is taken where its overload takes it, ParamCount's
  call where an Integer's takes it, as of any function without parameters; as values, their calls. }

{$APPTYPE CONSOLE}

type
  TF = function: Integer;
  TS = function(Index: Integer): string;
  TRF = reference to function: Integer;

procedure TakeF(F: TF); begin WriteLn('TakeF ', F()); end;
procedure TakeS(S: TS); begin WriteLn('TakeS ', S(2)); end;
procedure TakeRF(F: TRF); begin WriteLn('TakeRF ', F()); end;
procedure TakeFs(const A: array of TF); var I: Integer; begin for I := 0 to High(A) do WriteLn('TakeFs ', A[I]()); end;
procedure TakeNs(const A: array of Integer); begin WriteLn('TakeNs ', Length(A), ' ', A[0]); end;
procedure TakeConsts(const A: array of const); begin WriteLn('TakeConsts ', Length(A), ' ', A[0].VInteger, ' ', string(A[1].VUnicodeString)); end;
procedure TakeOv(F: TF); overload; begin WriteLn('TakeOv TF ', F()); end;
procedure TakeOv(N: Integer); overload; begin WriteLn('TakeOv Integer ', N); end;
procedure TakeOvS(S: TS); overload; begin WriteLn('TakeOvS TS ', S(1)); end;
procedure TakeOvS(const S: string); overload; begin WriteLn('TakeOvS string ', S); end;

var
  F: TF;
  S: TS;
  RF: TRF;
begin
  F := ParamCount;
  WriteLn(F());
  TakeF(ParamCount);
  TakeS(ParamStr);
  TakeRF(ParamCount);
  RF := ParamCount;
  WriteLn(RF());
  TakeFs([ParamCount, ParamCount]);
  F := @ParamCount;
  WriteLn(F());
  WriteLn(Assigned(F));
  WriteLn(@F = @ParamCount);
  S := ParamStr;
  WriteLn(S(1), ' ', S(2), ' [', S(3), ']');
  TakeOv(ParamCount);
  TakeOvS(ParamStr);
  TakeNs([ParamCount]);
  TakeConsts([ParamCount, ParamStr(1)]);
  WriteLn(ParamCount + 1, ' ', ParamStr(ParamCount), ' ', System.ParamCount, ' ', System.ParamStr(1));
  WriteLn(Integer(ParamCount));
end.

(* Arguments: one two *)
(* Output:
2
TakeF 2
TakeS two
TakeRF 2
2
TakeFs 2
TakeFs 2
2
TRUE
TRUE
one two []
TakeOv Integer 2
TakeOvS TS one
TakeNs 1 2
TakeConsts 2 2 one
3 two 2 one
2
*)
