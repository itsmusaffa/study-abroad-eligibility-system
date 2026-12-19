# ভিডিও ফিচার ইনস্টলেশন গাইডলাইন

## ফাইলসমূহ:
1. Views/Home/Index.cshtml - হোম পেজে ভিডিও সেকশন যোগ করা
2. wwwroot/css/site.css - ভিডিও সেকশনের স্টাইল (ডার्क নেভি ব্যাকগ্রাউন্ড)
3. wwwroot/videos/ - এখানে আপনার intro.mp4 রাখুন
4. wwwroot/images/ - এখানে video-poster.jpg রাখুন (ঐচ্ছিক)

## গিটহাবে আপলোড করার পদ্ধতি:
১. গিটহাবে যান: https://github.com/itsmusaffa/study-abroad-eligibility-system
২. Add file → Upload files
৩. এই ফাইলগুলো আপলোড করুন:
   - StudyAbroad/Views/Home/Index.cshtml
   - StudyAbroad/wwwroot/css/site.css
   - StudyAbroad/wwwroot/videos/intro.mp4 (আপনার ভিডিও)
   - StudyAbroad/wwwroot/images/video-poster.jpg (ঐচ্ছিক)
৪. Commit changes করুন

## লোকালি টেস্ট করতে:
dotnet run --urls http://localhost:5000
পরে http://localhost:5000 খুলুন ভিডিও সেকশন দেখতে পাবেন।
