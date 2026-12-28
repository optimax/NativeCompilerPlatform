program UntypedReadStrErrors;
{ Read, ReadLn, Str, Val and BlockRead of an untyped parameter's value (TO-DO-PAS "Native Pascal: E2055 and E2008 for ReadLn
  and Str of an Untyped Parameter, as dcc64"; the Language Reference's section 16, item 246 removed), as dcc64 37.0 reports
  them: Read and ReadLn of a var or an out one, from Input or a text file, beside other variables, in a routine nested in its
  routine, E2055 at the token after it, each one, the flood control leaving out those close together on a line (a const one
  E2064, as before); Read and Write of a typed file E2010 naming its element type, a const one's too; Str's value E2008,
  then the text given to its string variable warned of (W1057), at its width's colon where that is on a later line (a
  string's value so too), with a precision E2008 alone and nothing more in the routine, Str(X) of one E2008 alone; Str's
  string variable E2008, again at the token after the call; Val's variable and code, BlockRead's count read E2008; a
  typecast of one taken as before; Str(X) of a type parameter's value E2008 alone. Written for these checks; the lines are
  dcc64 37.0's. }
{$APPTYPE CONSOLE}

type
  TRec = record
    A: Integer;
  end;

  TG<T> = class
    procedure One(X: T);
  end;

var
  F: Text;
  FI: file of Integer;
  FR: file of TRec;
  FU: file;
  S: string;
  SS: ShortString;
  I, Code: Integer;

procedure ReadVar(var X);
begin
  ReadLn(X);
end;

procedure ReadOut(out X);
begin
  Read(X);
end;

procedure ReadText(var X);
begin
  ReadLn(F, X);
  Read(F, X);
end;

procedure ReadConst(const X);
begin
  ReadLn(X);
end;

procedure ReadAmong(var X);
var
  N: Integer;
begin
  ReadLn(N, X, S);
end;

procedure ReadTwo(var X; var Y);
begin
  ReadLn(X, Y);
  ReadLn(X,
    Y);
  ReadLn(X); ReadLn(Y);
end;

procedure ReadNested(var X);
  procedure Inner;
  begin
    ReadLn(X);
  end;
begin
  Inner;
end;

procedure TypedFiles(var X; var Y; const Z);
begin
  Read(FI, X);
  Write(FI, X);
  Read(FI, I, X,
    Y);
  Write(FR, Z);
  Read(FI, Z);
end;

procedure StrValue(var X);
begin
  Str(X, S);
end;

procedure StrWidth(const X);
begin
  Str(X:5, S);
end;

procedure StrShort(var X);
begin
  Str(X, SS);
end;

procedure StrWidthLater(var X);
begin
  Str(X
    :5, S);
  Str(S
    :5, S);
end;

procedure StrPrecision(var X);
begin
  Str(X:5:2, S);
  I := Missing;
end;

procedure StrAlone(var X);
begin
  Str(X);
end;

procedure StrText(var X);
begin
  Str(1, X);
  Str(1, X)
    ;
end;

procedure ValUntyped(var X);
var
  V: Integer;
begin
  Val(S, X, Code);
  Val(S, V, X);
  Val(S, X);
end;

procedure BlockCount(var X);
begin
  BlockRead(FU, S, 1, X);
end;

procedure Typecasts(var X);
begin
  ReadLn(Integer(X));
  Str(Integer(X), SS);
  Val(S, Integer(X), Code);
end;

procedure TG<T>.One(X: T);
begin
  Str(X);
end;

begin
end.
