namespace Anam.Engine;

/// <summary>Instruction opcodes of Anam's purpose-built eight-register virtual ISA.</summary>
public enum OpCode : byte
{
    Nop = 0x00,
    ReadSpike = 0x01,     // reg
    LoadImmediate = 0x02, // reg, byte
    Move = 0x03,          // destination, source
    Add = 0x04,           // destination, source
    Subtract = 0x05,      // destination, source
    GreaterThan = 0x06,   // destination, left, right
    JumpIfZero = 0x07,    // reg, target_lo, target_hi
    Jump = 0x08,          // target_lo, target_hi
    Transmit = 0x09,      // reg
    LoadMemory = 0x0A,    // reg, address
    StoreMemory = 0x0B,   // address, reg
    Yield = 0x0C,
    Halt = 0x0D,
    ReadEventKind = 0x0E, // register: 0 = regular spike, 1 = feedback
    ReadProgramByte = 0x0F, // register, address_lo, address_hi
    WriteImmediate = 0x10,  // address_lo, address_hi, source register; CONST operand only
    /// <summary>Clone active code into the private candidate buffer.</summary>
    BeginEdit = 0x11,
    /// <summary>Replace any candidate byte: address16, source register.</summary>
    Patch = 0x12,
    /// <summary>Validate and atomically commit candidate; status register; ends activation.</summary>
    Commit = 0x13,
    /// <summary>Discard candidate.</summary>
    AbortEdit = 0x14,
    /// <summary>Copy RAM prefix to candidate; length register (1..255).</summary>
    Stage = 0x15,
    /// <summary>Run candidate in scratch RAM; input, output RAM[0], status registers.</summary>
    Trial = 0x16,
    /// <summary>Install candidate in first unused local neuron; result register (255=failure).</summary>
    Recruit = 0x17,
    /// <summary>Set outgoing synapse; target register, strength register (0 removes).</summary>
    Link = 0x18,
    /// <summary>Preserve one active program for later restoration.</summary>
    SaveCode = 0x19,
    /// <summary>Restore saved program atomically; status register; ends activation.</summary>
    RestoreCode = 0x1A,
    /// <summary>Read v2 source ID; 255 for external or legacy input.</summary>
    ReadSource = 0x1B,
    /// <summary>Read v2 correlation into low and high registers; zero for legacy input.</summary>
    ReadCorrelation = 0x1C,
    /// <summary>Prepare circuit from RAM descriptor; address, length and status registers.</summary>
    CircuitBegin = 0x1D,
    /// <summary>Evaluate prepared circuit; validity and training-score registers.</summary>
    CircuitTrial = 0x1E,
    /// <summary>Atomically publish a validated proposal; status register.</summary>
    CircuitCommit = 0x1F,
    /// <summary>Discard the author's pending circuit proposal.</summary>
    CircuitAbort = 0x20,
    /// <summary>Indirect private RAM load; destination and address registers.</summary>
    LoadIndirect = 0x21,
    /// <summary>Indirect private RAM store; address and source registers.</summary>
    StoreIndirect = 0x22
}
