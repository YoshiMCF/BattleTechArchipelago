using System;

namespace BattleTechArchipelago;

public static class UriExtensions {
	public static Uri CreateWithNewPort(this Uri uri, uint port) {
		UriBuilder builder = new UriBuilder(uri) {
			Port = (int)port
		};
		return builder.Uri;
	}
}
