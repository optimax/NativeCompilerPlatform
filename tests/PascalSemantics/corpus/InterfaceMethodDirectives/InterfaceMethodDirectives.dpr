program InterfaceMethodDirectives;

{$APPTYPE CONSOLE}

// An interface's method directives, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: Interface Method Directives
// Ranked, H2219 and E2228, as dcc64"): overload, the calling conventions, the hints, dispid and noreturn taken in any
// order, twice too, library right after the heading; any other directive, and any identifier after a method (a field's
// name in a class), E2070 at it, what follows it skipped. After a directive, where no semicolon is, "';' expected" at the
// token there, the tokens up to the semicolon or the next identifier skipped, which is the next directive. dcc64's lines.
// Written for these checks.

type
  ITaken = interface
    procedure T1; stdcall; overload;
    procedure T2; overload; safecall;
    procedure T3; deprecated 'gone'; cdecl; platform;
    procedure T4; dispid 4; experimental;
    procedure T5; pascal; register; winapi; noreturn;
    procedure T6; overload; overload; dispid 6; dispid 7;
    procedure T7; library; overload;
    procedure T8; library;
  end;

  IRefused = interface
    procedure R1; virtual; stdcall;
    procedure R2; stdcall;      virtual;
    procedure R3; reintroduce;      abstract;
    procedure R4(var Msg); message 5; overload;
    procedure R5; dynamic;      override;      final;
    procedure R6; static;      export;      unsafe;
    procedure R7(A: Integer); cdecl; varargs;
    procedure R8; far;      near;      local;
    procedure R9; assembler;      forward;      external;
    procedure R10; delayed;
  end;

  IUnknownNames = interface
    procedure U1; overload; Missing;
    procedure U2; virtual; Missing;
    procedure U3; virtual;      Missing;
    procedure U4;
    Field: Integer;
    function U5: Integer; Z1, Z2: Integer;
    procedure U6(A: Missing1); virtual;
  end;

  ISkipped = interface
    procedure S1; Foo 1          2;
    procedure S2; Foo 1          Bar;
    procedure S3; Foo          :          Integer;
    procedure S4; virtual          5;
    procedure S5; message          5          6;
    procedure S6; Foo          (1, 2)          Bar;
    procedure S7; external 'a.dll'          name 'b';       stdcall;
    procedure S8; Foo          overload;
    procedure S9; stdcall          Bar;
    procedure S10; overload;        virtual
  end;

  IAfter = interface
    procedure A1; Foo           end;

begin
end.
