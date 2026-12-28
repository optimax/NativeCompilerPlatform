program ImplicitOperatorErrors;
{ A record's class operators Implicit where dcc64 37.0 takes none (TO-DO-PAS "Native Pascal: A Record's Implicit
  Operators Beside One to a Set"), its diagnostics on dcc64's lines: two operators that rank alike, to Cardinal and to a
  distinct type of it, for an Integer, a Word, an Int64 and a constant (E2010, E2089 in a typecast, E2250 for overloads
  neither takes), overloads each taking a record by an operator to its own type (E2251), a constant cast to a record
  (E2089), a type no operator converts (E2010), and operators applied to a record without its operators (E2015), a var
  argument (E2033) and Write (E2054). Written for these checks. }

type
  TFormatFlag = (ffLeft, ffCenter, ffRight);
  TFormat = set of TFormatFlag;
  TDrawFlags = Cardinal;
  TDistinct = type Cardinal;

  TOther = record
    V: Cardinal;
  end;

  TFlags = record
    Value: Cardinal;
    class operator Implicit(Value: TFormat): TFlags;
    class operator Implicit(Value: TFlags): TFormat;
    class operator Implicit(Value: TDrawFlags): TFlags;
    class operator Implicit(Value: TFlags): TDrawFlags;
  end;

  TTwin = record
    Value: Cardinal;
    class operator Implicit(Value: Cardinal): TTwin;
    class operator Implicit(Value: TTwin): Cardinal;
    class operator Implicit(Value: TDistinct): TTwin;
    class operator Implicit(Value: TTwin): TDistinct;
  end;

class operator TFlags.Implicit(Value: TFormat): TFlags;
begin
  Result.Value := 0;
end;

class operator TFlags.Implicit(Value: TFlags): TFormat;
begin
  Result := [];
end;

class operator TFlags.Implicit(Value: TDrawFlags): TFlags;
begin
  Result.Value := Value;
end;

class operator TFlags.Implicit(Value: TFlags): TDrawFlags;
begin
  Result := Value.Value;
end;

class operator TTwin.Implicit(Value: Cardinal): TTwin;
begin
  Result.Value := Value;
end;

class operator TTwin.Implicit(Value: TTwin): Cardinal;
begin
  Result := Value.Value;
end;

class operator TTwin.Implicit(Value: TDistinct): TTwin;
begin
  Result.Value := Value;
end;

class operator TTwin.Implicit(Value: TTwin): TDistinct;
begin
  Result := Value.Value;
end;

procedure TakeInteger(V: Integer);
begin
end;

procedure TakeVarCardinal(var V: Cardinal);
begin
end;

procedure Mark(V: Cardinal); overload;
begin
end;

procedure Mark(V: TDistinct); overload;
begin
end;

procedure Pick(V: Cardinal); overload;
begin
end;

procedure Pick(S: TFormat); overload;
begin
end;

procedure Prefer(V: Int64); overload;
begin
end;

procedure Prefer(V: UInt64); overload;
begin
end;

var
  C: Cardinal;
  I: Integer;
  W: Word;
  L: Int64;
  S: TFormat;
  O: TOther;
  F: TFlags;
  Twin: TTwin;
begin
  C := 1; I := 2; W := 3; L := 4; S := []; O.V := 5; F.Value := 6; Twin.Value := 7;
  Twin := I;
  I := Twin;
  Twin := W;
  L := Twin;
  Twin := 5;
  W := Word(Twin);
  Twin := TTwin(W);
  TakeInteger(Twin);
  Prefer(Twin);
  Mark(Twin);
  Pick(F);
  Twin := TTwin(5);
  O := TOther(7);
  O := F;
  F := O;
  S := F + [ffLeft];
  if ffLeft in F then C := 0;
  if F = C then C := 0;
  C := F or 1;
  TakeVarCardinal(F);
  Write(F);
end.
