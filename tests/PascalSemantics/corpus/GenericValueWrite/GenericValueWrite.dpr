program GenericValueWrite;

{ A value of a type parameter written by Write, Writeln and Str in a generic body, as dcc64 37.0 reports it (TO-DO-PAS
  "Native Pascal: E2054 for Writeln of a Value of an Unconstrained Type Parameter"): E2054 in Write and Writeln, of any
  constraints, with a width and a precision too, to a text file too, the statement's first such value's; in Str, E2008, then
  W1057 for the short string Str makes given to a string or a WideString (none to a short string or an AnsiString, nor
  with a precision written, after which dcc64 reports nothing more in its routine). }

{$APPTYPE CONSOLE}

type
  IFoo = interface end;
  TBase = class end;
  TFoo = class end;
  TGen<T> = class
    F: T;
    procedure Show(X: T);
    procedure Text(X: T);
    procedure Precision(X: T);
  end;
  TCls<T: class> = class
    procedure Show(X: T);
  end;
  TRec<T: record> = class
    procedure Show(X: T);
  end;
  TCtor<T: constructor> = class
    procedure Show(X: T);
  end;
  TBased<T: TBase> = class
    procedure Show(X: T);
  end;
  TIntf<T: IFoo> = class
    procedure Show(X: T);
  end;
  TUtil = class
    class procedure Go<T>(X: T);
  end;

procedure TGen<T>.Show(X: T);
var
  I: Integer;
  O: TFoo;
  Fl: TextFile;
begin
  Write(X);
  WriteLn(X);
  WriteLn('a', X, 'b');
  Write(X:5);
  Write(X:5:2);
  WriteLn(Fl, X);
  WriteLn(Output, X);
  Write(Self.F);
  Write(F);
  Write(I, X, I);
  Write(X, X, X);
  Write(X, O);
  Write(O, X);
  Write(I);
end;

procedure TGen<T>.Text(X: T);
var
  S: string;
  SS: ShortString;
  A: AnsiString;
  W: WideString;
begin
  Str(X, S);
  Str(X, SS);
  Str(X, A);
  Str(X, W);
  Str(X:5, S);
end;

procedure TGen<T>.Precision(X: T);
var
  S: string;
begin
  Str(X:5:2, S);
end;

procedure TCls<T>.Show(X: T);
var
  S: string;
begin
  Write(X);
  WriteLn(X);
  Str(X, S);
  WriteLn(X.ClassName);
end;

procedure TRec<T>.Show(X: T);
var
  S: string;
begin
  Write(X);
  WriteLn(X);
  Str(X, S);
end;

procedure TCtor<T>.Show(X: T);
begin
  Write(X);
end;

procedure TBased<T>.Show(X: T);
begin
  Write(X);
end;

procedure TIntf<T>.Show(X: T);
begin
  Write(X);
end;

class procedure TUtil.Go<T>(X: T);
begin
  WriteLn(X);
end;

begin
end.
