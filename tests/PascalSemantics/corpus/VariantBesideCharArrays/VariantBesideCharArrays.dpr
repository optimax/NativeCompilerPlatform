program VariantBesideCharArrays;
{ A Variant or an OleVariant beside an array of Char in + or a comparison: E2008, after W1058 naming the variant's type
  and 'ShortString' where the variant is the left operand; beside a character pointer or an array of AnsiChar W1058
  alone, at dcc64 37.0's lines (TO-DO-PAS "Native Pascal: Warnings W1057 and W1058"). }

{$APPTYPE CONSOLE}

type
  TCharArray = array[0..3] of Char;
  TAnsiArray = array[0..3] of AnsiChar;

var
  V: Variant;
  OV: OleVariant;
  CA: TCharArray;
  AA: TAnsiArray;
  PC: PChar;
  B: Boolean;
  N: Integer;

procedure P1; begin B := V = CA; end;
procedure P2; begin B := CA = V; end;
procedure P3; begin B := V < CA; end;
procedure P4; begin B := CA <> V; end;
procedure P5; begin N := Length(V + CA); end;
procedure P6; begin N := Length(CA + V); end;
procedure P7; begin B := OV = CA; end;
procedure P8; begin B := CA >= OV; end;
procedure P9; begin B := OV = PC; end;
procedure P10; begin B := AA > OV; end;
procedure P11; begin B := V = 'abcd'; end;

begin
end.
