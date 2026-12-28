unit ConcatAfterMovedPointerUnit;
{ ConcatAfterMovedPointer's unit: a method's and a class method's Concat after a moved character pointer and a Variant's
  AnsiString. }

interface

type
  TJoiner = class
    Tag: AnsiString;
    procedure Join(PA: PAnsiChar; I: Integer);
    class function Joined(PA: PAnsiChar; I: Integer; const V: Variant): AnsiString;
  end;

implementation

procedure Show(const S: AnsiString); overload;
begin
  WriteLn('AnsiString ', Length(S), ' [', S, ']');
end;

procedure Show(const S: string); overload;
begin
  WriteLn('string ', Length(S), ' [', S, ']');
end;

procedure TJoiner.Join(PA: PAnsiChar; I: Integer);
begin
  Show(Concat(PA, I, 'k'));
  Show(Concat(PA, I, 'kl'));
  Show(Concat(PA, I, Tag));
  Show(Concat(PA, I, 'k', Tag));
end;

class function TJoiner.Joined(PA: PAnsiChar; I: Integer; const V: Variant): AnsiString;
begin
  Result := Concat(V, PA, 'w') + Concat(PA, I, '!');
end;

end.
