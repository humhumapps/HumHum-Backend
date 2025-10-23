'use strict';
const MANIFEST = 'flutter-app-manifest';
const TEMP = 'flutter-temp-cache';
const CACHE_NAME = 'flutter-app-cache';
const RESOURCES = {
  "android-chrome-192x192.png": "8402206c07b04594cc10595378b509f9",
"android-chrome-512x512.png": "a8b5ab79093b128d9db4ba251af66b2d",
"apple-touch-icon.png": "adf78d0ef7c7eb56d9c30f36c0d1670e",
"assets/AssetManifest.json": "0ad66e0dc56ad45cc63b81f0d95587d0",
"assets/FontManifest.json": "3531d63072d214879dba6bf58ba0ecbe",
"assets/fonts/BalooBhaijaan2-Regular.ttf": "568284ba25f0f6ecfeeb85fcd1a20cee",
"assets/fonts/MaterialIcons-Regular.otf": "e7069dfd19b331be16bed984668fe080",
"assets/fonts/Poppins-Regular.ttf": "41e8dead03fb979ecc23b8dfb0fef627",
"assets/images/captain_multiple_orders_pin.png": "a2e8d3e4d2cd353b7478e0d632aa2069",
"assets/images/captain_one_order_pin.png": "660b81d01df12794cea999838f942ce2",
"assets/images/captain_pin.png": "daa6849d8bb968d05801d8418f51c068",
"assets/images/captain_two_orders_pin.png": "cbd84518cd14e0865bcc1a05df03c453",
"assets/images/client_pin.png": "1b4fe7ade35b2a3a6129b86ad2d52d50",
"assets/images/client_pin_accepted.png": "01774ce2c423a7bca311be348e6be919",
"assets/images/client_pin_cancelled.png": "be908bb899afdc1f1700a74200ffa937",
"assets/images/client_pin_completed.png": "d94daf384cf325a66bd73dcd979e03df",
"assets/images/client_pin_confirmed.png": "5905cfe538970aac2400daa79a5d8e0a",
"assets/images/client_pin_no_captain_found.png": "af6f8b6008805426a301c1aee4a9ce61",
"assets/images/client_pin_picked_up.png": "6b7b8eb75cc8d17bd779d3d99d414d4d",
"assets/images/company_captain_multiple_orders_pin.png": "ede2bc2da13b63903b0429eee76e39a7",
"assets/images/company_captain_one_order_pin.png": "0ed52add4561e988ac3436797d6c175b",
"assets/images/company_captain_pin.png": "0a8fbf7afcf8aae63355880ef8f4ca29",
"assets/images/company_captain_two_orders_pin.png": "4edbffa3ca46cb112cdf08d7c0ab105a",
"assets/images/dark_background.svg": "1702e9e839ffdc83be759f75e73a0a61",
"assets/images/logo.png": "e8948a638114a1d9ab966b6ba1db83c5",
"assets/images/salary_captain_multiple_orders_pin.png": "0bb26fff1e121a571ef16496f4499613",
"assets/images/salary_captain_one_order_pin.png": "cab15e5520b8e3c24f518569918f41c3",
"assets/images/salary_captain_pin.png": "fb55ee0d19b548e41b59dc4753bce5a3",
"assets/images/salary_captain_two_orders_pin.png": "b85bcfbd131dd39c394acad4ff86b05c",
"assets/images/splash_screen_background.gif": "a7aa19df0610b90e42b1a141cb769525",
"assets/images/store_pin.png": "2b75023d48ebf1617b9d0f3c076e6e89",
"assets/images/store_pin_accepted.png": "47d0e32f960cdc9b8a34db91d75de512",
"assets/images/store_pin_cancelled.png": "4a6f77291482ceb93f0ec120bbad9f2c",
"assets/images/store_pin_completed.png": "4201a581b38e4539f6bc104333865552",
"assets/images/store_pin_confirmed.png": "e777117da638ce3967abd2f161f9a69d",
"assets/images/store_pin_no_captain_found.png": "5901483876b0ddc252a7436451f17865",
"assets/images/store_pin_picked_up.png": "a0561c936dbfbe2eb5a4f1f223a271f1",
"assets/images/user.png": "5cb1ddb8024cf50a5075285b2fa29c5e",
"assets/NOTICES": "7ebef6df1990903afae722aa957bd86e",
"browserconfig.xml": "7f2b2f8a4c6863cc7be0a1e4b7963bd9",
"canvaskit/canvaskit.js": "97937cb4c2c2073c968525a3e08c86a3",
"canvaskit/canvaskit.wasm": "3de12d898ec208a5f31362cc00f09b9e",
"canvaskit/profiling/canvaskit.js": "c21852696bc1cc82e8894d851c01921a",
"canvaskit/profiling/canvaskit.wasm": "371bc4e204443b0d5e774d64a046eb99",
"favicon-16x16.png": "57d08b3b09ba32454687129c7295b11a",
"favicon-32x32.png": "b218183e70bba7a271347228eb491147",
"favicon.ico": "8534fb615017bd02c0a99ac4dee5ce67",
"firebase-messaging-sw.js": "098cc780255249313bfa2aaea5f31770",
"flutter.js": "a85fcf6324d3c4d3ae3be1ae4931e9c5",
"index.html": "b3d8e2cdff6173316ef7d16da0a95add",
"/": "b3d8e2cdff6173316ef7d16da0a95add",
"main.dart.js": "82843ecc5cc14f58617997f779015e0c",
"manifest.json": "3f59c24a8f7f8f7ada6159b03c378c80",
"mstile-150x150.png": "3ace2d31ed8dd208c1d260b0326fa512",
"safari-pinned-tab.svg": "e40d0813bcff268e8add9d267037cc9e",
"version.json": "9bbf0a5a8dfadc80e71a611aa22b8fb1"
};

// The application shell files that are downloaded before a service worker can
// start.
const CORE = [
  "main.dart.js",
"index.html",
"assets/AssetManifest.json",
"assets/FontManifest.json"];
// During install, the TEMP cache is populated with the application shell files.
self.addEventListener("install", (event) => {
  self.skipWaiting();
  return event.waitUntil(
    caches.open(TEMP).then((cache) => {
      return cache.addAll(
        CORE.map((value) => new Request(value, {'cache': 'reload'})));
    })
  );
});

// During activate, the cache is populated with the temp files downloaded in
// install. If this service worker is upgrading from one with a saved
// MANIFEST, then use this to retain unchanged resource files.
self.addEventListener("activate", function(event) {
  return event.waitUntil(async function() {
    try {
      var contentCache = await caches.open(CACHE_NAME);
      var tempCache = await caches.open(TEMP);
      var manifestCache = await caches.open(MANIFEST);
      var manifest = await manifestCache.match('manifest');
      // When there is no prior manifest, clear the entire cache.
      if (!manifest) {
        await caches.delete(CACHE_NAME);
        contentCache = await caches.open(CACHE_NAME);
        for (var request of await tempCache.keys()) {
          var response = await tempCache.match(request);
          await contentCache.put(request, response);
        }
        await caches.delete(TEMP);
        // Save the manifest to make future upgrades efficient.
        await manifestCache.put('manifest', new Response(JSON.stringify(RESOURCES)));
        return;
      }
      var oldManifest = await manifest.json();
      var origin = self.location.origin;
      for (var request of await contentCache.keys()) {
        var key = request.url.substring(origin.length + 1);
        if (key == "") {
          key = "/";
        }
        // If a resource from the old manifest is not in the new cache, or if
        // the MD5 sum has changed, delete it. Otherwise the resource is left
        // in the cache and can be reused by the new service worker.
        if (!RESOURCES[key] || RESOURCES[key] != oldManifest[key]) {
          await contentCache.delete(request);
        }
      }
      // Populate the cache with the app shell TEMP files, potentially overwriting
      // cache files preserved above.
      for (var request of await tempCache.keys()) {
        var response = await tempCache.match(request);
        await contentCache.put(request, response);
      }
      await caches.delete(TEMP);
      // Save the manifest to make future upgrades efficient.
      await manifestCache.put('manifest', new Response(JSON.stringify(RESOURCES)));
      return;
    } catch (err) {
      // On an unhandled exception the state of the cache cannot be guaranteed.
      console.error('Failed to upgrade service worker: ' + err);
      await caches.delete(CACHE_NAME);
      await caches.delete(TEMP);
      await caches.delete(MANIFEST);
    }
  }());
});

// The fetch handler redirects requests for RESOURCE files to the service
// worker cache.
self.addEventListener("fetch", (event) => {
  if (event.request.method !== 'GET') {
    return;
  }
  var origin = self.location.origin;
  var key = event.request.url.substring(origin.length + 1);
  // Redirect URLs to the index.html
  if (key.indexOf('?v=') != -1) {
    key = key.split('?v=')[0];
  }
  if (event.request.url == origin || event.request.url.startsWith(origin + '/#') || key == '') {
    key = '/';
  }
  // If the URL is not the RESOURCE list then return to signal that the
  // browser should take over.
  if (!RESOURCES[key]) {
    return;
  }
  // If the URL is the index.html, perform an online-first request.
  if (key == '/') {
    return onlineFirst(event);
  }
  event.respondWith(caches.open(CACHE_NAME)
    .then((cache) =>  {
      return cache.match(event.request).then((response) => {
        // Either respond with the cached resource, or perform a fetch and
        // lazily populate the cache only if the resource was successfully fetched.
        return response || fetch(event.request).then((response) => {
          if (response && Boolean(response.ok)) {
            cache.put(event.request, response.clone());
          }
          return response;
        });
      })
    })
  );
});

self.addEventListener('message', (event) => {
  // SkipWaiting can be used to immediately activate a waiting service worker.
  // This will also require a page refresh triggered by the main worker.
  if (event.data === 'skipWaiting') {
    self.skipWaiting();
    return;
  }
  if (event.data === 'downloadOffline') {
    downloadOffline();
    return;
  }
});

// Download offline will check the RESOURCES for all files not in the cache
// and populate them.
async function downloadOffline() {
  var resources = [];
  var contentCache = await caches.open(CACHE_NAME);
  var currentContent = {};
  for (var request of await contentCache.keys()) {
    var key = request.url.substring(origin.length + 1);
    if (key == "") {
      key = "/";
    }
    currentContent[key] = true;
  }
  for (var resourceKey of Object.keys(RESOURCES)) {
    if (!currentContent[resourceKey]) {
      resources.push(resourceKey);
    }
  }
  return contentCache.addAll(resources);
}

// Attempt to download the resource online before falling back to
// the offline cache.
function onlineFirst(event) {
  return event.respondWith(
    fetch(event.request).then((response) => {
      return caches.open(CACHE_NAME).then((cache) => {
        cache.put(event.request, response.clone());
        return response;
      });
    }).catch((error) => {
      return caches.open(CACHE_NAME).then((cache) => {
        return cache.match(event.request).then((response) => {
          if (response != null) {
            return response;
          }
          throw error;
        });
      });
    })
  );
}
