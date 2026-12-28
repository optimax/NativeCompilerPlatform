program ReadTypedFileTypes;

{ Read of a typed file into a variable of another type than its element's, as dcc64 37.0 checks it (TO-DO-PAS "Native
  Pascal: E2055 for Read and ReadLn of a Pointer or a Record, as dcc64", its probes): E2010 naming the element's type
  and the variable's, of a smaller or a larger integer, a real, a record, another record of the same fields, a
  character, a pointer, alone before a missing parenthesis, among other arguments. Written for these checks; the lines
  are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TR = record A: Integer; end;
  TR2 = record A: Integer; end;

var
  I: Integer; B: Byte; I64: Int64; X: Double; R: TR; R2: TR2; C: Char; S: string; P: Pointer;
  FI: file of Integer; FR: file of TR; FB: file of Byte;

procedure T1;
begin
  Read(FI, B);
end;

procedure T2;
begin
  Read(FI, I64);
end;

procedure T3;
begin
  Read(FI, X);
end;

procedure T4;
begin
  Read(FI, R);
end;

procedure T5;
begin
  Read(FR, R2);
end;

procedure T6;
begin
  Read(FR, I);
end;

procedure T7;
begin
  Read(FB, I);
end;

procedure T8;
begin
  Read(FI, C);
end;

procedure T9;
begin
  Read(FI, P;
  I := 'a';
end;

procedure T10;
begin
  Read(FI, I, P, I);
end;

begin
  I := 0;
end.
