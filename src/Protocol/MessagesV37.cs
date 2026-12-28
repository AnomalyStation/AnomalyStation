namespace Anomaly.Protocol;

// Version 37 (M8z, D243): what the M8z slices add. (Slice C's climb-walkable bit of a cell and OnClimbable flag of the own capsule are gone since version 128: a body has
// a height, and stands on the boxes under it.)
// Slice B (the strip menu, D238): the radial's Strip is a hint whose action is
// ContextHintAction.DropOntoSelf (MessagesV36.cs, value 3): choosing it sends a Drop of the hinted mob onto the own mob, which is tg's
// drag of a mob onto oneself and opens its strip window (a long drag, never a quick drag as a click). The hint's wire layout is
// version 36's; only the action byte's range grows (0..3).
