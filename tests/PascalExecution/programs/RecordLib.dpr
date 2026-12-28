library RecordLib;

{ A library exporting routines of records passed by reference (TO-DO-PAS "Native Pascal: exports and Method Code of
  By-Reference Records"), which RecordLibUser imports: a const record of more than 8 bytes in stdcall, one of 8 bytes in
  Delphi's own convention, and a const [Ref] one, each the caller's variable, what the routine writes through its address
  reaching it. }

type
  TBox = record
    Left, Top, Right, Bottom: Integer;
  end;

  TSmall = record
    A, B: Integer;
  end;

  PBox = ^TBox;
  PSmall = ^TSmall;

function Area(const R: TBox): Integer; stdcall;
begin
  Result := (R.Right - R.Left) * (R.Bottom - R.Top);
end;

procedure Grow(const R: TBox); stdcall;
begin
  PBox(@R)^.Right := R.Right + 10;
end;

function BoxAt(const R: TBox; P: Pointer): Boolean; stdcall;
begin
  Result := Pointer(@R) = P;
end;

function SumSmall(const R: TSmall): Integer;
begin
  Result := R.A + R.B;
end;

function SmallAt(const R: TSmall; P: Pointer): Boolean;
begin
  Result := Pointer(@R) = P;
end;

procedure Bump(const [Ref] R: TSmall); stdcall;
begin
  Inc(PSmall(@R)^.A);
end;

exports
  Area, Grow, BoxAt, SumSmall, SmallAt, Bump;

end.
