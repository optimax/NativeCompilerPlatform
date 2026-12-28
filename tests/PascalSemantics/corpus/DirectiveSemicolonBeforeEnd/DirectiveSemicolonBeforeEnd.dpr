program DirectiveSemicolonBeforeEnd;

{$APPTYPE CONSOLE}

// A class's method whose last directive is written without its semicolon before the class's end, as dcc64 37.0 reports
// it (TO-DO-PAS "Native Pascal: Type Expected After a Directive dcc64 Reads as a Field's Name, and a Message Method's
// Constants Read On"): "';' expected but 'END' found", on the end's line after virtual, dynamic, abstract, overload,
// reintroduce, final, override and message, on the directive's line after a calling convention, a hint, static, unsafe,
// inline, export and noreturn, which dcc64 reads to the token after them; after a directive it does not take, read as a
// field's name, "',' or ':' expected" there (varargs in a class). The methods are not implemented (E2065). dcc64's lines.
// Written for these checks.

type
  TA = class
    procedure V; virtual;
  end;
  T0 = class
    procedure M; virtual
  end;
  T1 = class
    procedure M; dynamic
  end;
  T2 = class
    procedure M; virtual; abstract
  end;
  T3 = class
    procedure M; overload
  end;
  T4 = class
    procedure M; reintroduce
  end;
  T5 = class
    procedure M; virtual; final
  end;
  T6 = class
    procedure M; cdecl
  end;
  T7 = class
    procedure M; stdcall
  end;
  T8 = class
    procedure M; safecall
  end;
  T9 = class
    procedure M; register
  end;
  T10 = class
    procedure M; pascal
  end;
  T11 = class
    procedure M; winapi
  end;
  T12 = class
    procedure M; deprecated
  end;
  T13 = class
    procedure M; platform
  end;
  T14 = class
    procedure M; experimental
  end;
  T15 = class
    procedure M; inline
  end;
  T16 = class
    procedure M; export
  end;
  T17 = class
    procedure M; noreturn
  end;
  T18 = class
    procedure M(var Msg); message 5
  end;
  T19 = class
    procedure M; deprecated 'x'
  end;
  T20 = class(TA)
    procedure V; override
  end;
  T21 = class
    class procedure M; static
  end;
  T22 = class
    procedure M(A: Integer); cdecl; varargs
  end;
  T23 = class
    procedure M; unsafe
  end;

procedure TA.V; begin end;

begin
end.
