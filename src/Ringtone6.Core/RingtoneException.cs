namespace Ringtone6.Core;

public sealed class RingtoneException(string message, Exception? innerException = null) : Exception(message, innerException);
